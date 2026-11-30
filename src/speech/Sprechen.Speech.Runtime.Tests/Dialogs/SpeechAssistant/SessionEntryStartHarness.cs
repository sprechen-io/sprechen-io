using System.Diagnostics;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using Sprechen.Speech.State;
using Sprechen.Speech.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Führt den Sitzungsstart mit Testdoubles aus und protokolliert Aufnahme- und
/// Sprachausgabeaufrufe in derselben Zeitfolge. Sie ermöglicht Reihenfolgeprüfungen,
/// misst jedoch weder tatsächliche Wiedergabe noch physisches Mikrofonende.
/// </summary>
internal sealed class SessionEntryStartHarness
{
    private readonly List<(string Kind, string Detail, TimeSpan At)> _events = [];

    private SessionEntryStartHarness(List<(string, string, TimeSpan)> events)
    {
        _events = events;
    }

    /// <summary>
    /// Aufnahme- und Sprachausgabeaufrufe in aufgezeichneter Reihenfolge.
    /// </summary>
    public IReadOnlyList<(string Kind, string Detail, TimeSpan At)> Events => _events;

    public IReadOnlyList<string> Spoken =>
        [.. _events.Where(entry => entry.Kind == "speak").Select(entry => entry.Detail)];

    /// <summary>
    /// Führt den Erstkontakt mit vorgegebener Annahme der aufgelösten Sitzungssprache aus.
    /// </summary>
    public static Task<SessionEntryStartHarness> StartWithAcceptedEntryAsync(
        string isoCode,
        SessionEntryTimingTrace? timing = null)
        => StartCoreAsync(isoCode, studyCatalog: null, timing);

    /// <summary>
    /// Derselbe angenommene Erstkontakt mit gebundenem Studientoken und markierter Studienanwendung.
    /// </summary>
    public static Task<SessionEntryStartHarness> StartWithAcceptedStudyEntryAsync(string isoCode)
        => StartCoreAsync(isoCode, SessionEntryStartTestSetup.CreateStudyCatalog(), timing: null);

    private static async Task<SessionEntryStartHarness> StartCoreAsync(
        string isoCode,
        FormsCatalog? studyCatalog,
        SessionEntryTimingTrace? timing)
    {
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedIsoCode(isoCode);
        userLanguageState.SetSelectedPolitenessLevel(PolitenessLevel.Formal);

        var settingsWorkflow = new Mock<IUserLanguageSettingsWorkflow>(MockBehavior.Strict);
        settingsWorkflow
            .Setup(w => w.SaveSelectedLanguageAsync(isoCode, It.IsAny<CancellationToken>()))
            .Returns(ValueTask.FromResult(new UserLanguageSettings(isoCode, PolitenessLevel.Formal)));
        settingsWorkflow
            .Setup(w => w.ReadEntryOfferHeardIsoCodeAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.FromResult<string?>(null));
        var saveOfferMarker = settingsWorkflow
            .Setup(w => w.SaveEntryOfferHeardAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()));

        var host = new Mock<IDialogHost<SpeechAssistantEvent>>(MockBehavior.Strict);
        host.Setup(h => h.StartAsync(It.IsAny<IDialogFlow<SpeechAssistantEvent>>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        if (studyCatalog is not null)
        {
            host.Setup(h => h.DispatchToActiveAsync(
                    It.IsAny<SpeechAssistantStudySessionBoundEvent>(),
                    DispatchMode.Interrupt,
                    It.IsAny<CancellationToken>()))
                .Returns(ValueTask.CompletedTask);
        }

        host.Setup(h => h.DispatchToActiveAsync(
                It.IsAny<SpeechAssistantLanguageSelectedEvent>(),
                DispatchMode.Interrupt,
                It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);

        var clock = Stopwatch.StartNew();
        var events = new List<(string, string, TimeSpan)>();
        if (timing is null)
        {
            saveOfferMarker.Returns(ValueTask.CompletedTask);
        }
        else
        {
            saveOfferMarker.Returns(() =>
            {
                timing.Note("offer marker save mock invoked", clock.Elapsed);
                return ValueTask.CompletedTask;
            });
        }

        var textToSpeech = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);
        textToSpeech
            .Setup(p => p.SpeakAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns<string, string, CancellationToken>((text, _, _) =>
            {
                lock (events)
                {
                    var at = clock.Elapsed;
                    events.Add(("speak", text, at));
                    timing?.Note("TTS mock invoked", at);
                }

                return Task.CompletedTask;
            });

        var queued = new QueuedSpeechInputClient();

        // Den Sprachnamen aus dem Katalog lesen, damit die Testantwort dem tatsächlichen Angebot folgt.
        await EnqueueLanguageAnswerAsync(
            queued,
            VoiceInterfaceLanguageCatalog.CreateDefault().GetEndonym(LanguageCode.ParseIso6391(isoCode)));
        var speechClient = new SessionEntryLoggingSpeechInputClient(queued, events, clock, timing);

        IStudyTelemetryContext? studyTelemetryContext = null;
        if (studyCatalog is not null)
        {
            var boundStudy = new StudyTelemetryContext();
            boundStudy.SetStudyContext("x9jdln");
            studyTelemetryContext = boundStudy;
        }

        var context = SessionEntryStartTestSetup.CreateContext(
            SessionEntryStartTestSetup.CreateSignals(),
            SpeechAssistantContextTestFactory.CreateSetup(
                userLanguageState,
                settingsWorkflow.Object,
                formsCatalogDataClient: studyCatalog is null
                    ? null
                    : new FixedFormsCatalogDataClient(studyCatalog),
                studyTelemetryContext: studyTelemetryContext),
            new(speechClient, speechClient, speechClient),
            textToSpeech.Object);

        await using var service = new SpeechAssistantService(context, () => host.Object);
        await service.StartAsync(CancellationToken.None).AsTask().WaitAsync(TimeSpan.FromSeconds(30));

        return new SessionEntryStartHarness(events);
    }

    internal static async Task EnqueueLanguageAnswerAsync(QueuedSpeechInputClient client, string languageName)
    {
        await client.Queue.EnqueueRecordingAsync(new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, [new byte[] { 1, 2 }]));
        client.Queue.EnqueueTranscript(languageName);
    }
}
