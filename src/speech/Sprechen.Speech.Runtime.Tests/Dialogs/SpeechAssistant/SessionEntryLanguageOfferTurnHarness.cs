using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.App.Contracts.Evaluation;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.ModelRuntime.PromptTemplates;
using Sprechen.Speech.ModelRuntime.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using Sprechen.Speech.State;
using Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Verbindet die Einstiegsentscheidung mit Testdoubles für Sprachausgabeaufrufe,
/// Erkennungshinweise, Aufnahmeanzeige und versuchte Einstellungsänderungen.
/// </summary>
internal sealed class SessionEntryLanguageOfferTurnHarness
{
    private readonly bool _enabled;
    private readonly SimulatedInput _input;
    private readonly Observations _observations;

    private SessionEntryLanguageOfferTurnHarness(
        bool enabled,
        SessionEntryLanguageOfferDependencies dependencies,
        SimulatedInput input,
        Observations observations)
    {
        _enabled = enabled;
        _input = input;
        _observations = observations;
        Dependencies = dependencies;
        Turn = NextSession();
    }

    /// <summary>
    /// Erzeugt für eine Folgesitzung einen neuen Ablauf mit denselben Testdoubles und demselben Markerstand.
    /// </summary>
    public SessionEntryLanguageOfferTurn NextSession() => new(Dependencies, _enabled);

    /// <summary>
    /// Liefert je unterstützter Sprache eine skriptierte Antwort ohne erkannte Sprache.
    /// Die Anzahl folgt dem Katalog, damit zusätzliche Sprachen keine echten Wartefenster erzeugen.
    /// </summary>
    public static IReadOnlyList<string?> SilenceOnEveryRung()
        => [.. Enumerable.Repeat<string?>(null, VoiceInterfaceModelCatalog.SupportedLanguages.Count)];

    public SessionEntryLanguageOfferTurn Turn { get; }

    /// <summary>
    /// Stellt dieselben Testdoubles auch für direkte Prüfungen der beteiligten Dienste bereit.
    /// </summary>
    public SessionEntryLanguageOfferDependencies Dependencies { get; }

    public QueuedSpeechInputClient SpeechClient => _input.SpeechClient;

    /// <summary>
    /// Skriptiert die Zweiterkennung getrennt von den Antworten je Sprachangebot.
    /// Ohne vorbereitetes Ergebnis liefert sie kein Abbruchwort.
    /// </summary>
    public SessionEntrySecondHearingSpeechClient Recognition => _input.Recognition;

    /// <summary>
    /// Aufgezeichnete Protokolleinträge mit Schweregrad und Ereigniskennung für gezielte Prüfungen.
    /// </summary>
    public StructuredCapturingLogger<SessionEntryLanguageOfferTurn> Logged => _observations.Logged;

    /// <summary>
    /// Sprachausgabeaufrufe in ihrer Reihenfolge mit dem jeweils angeforderten Sprachcode.
    /// </summary>
    public IReadOnlyList<SpokenSegment> Spoken => _observations.Spoken;

    /// <summary>
    /// An den Einstellungsablauf übergebene Sprachcodes, einschließlich fehlgeschlagener Schreibversuche.
    /// </summary>
    public IReadOnlyList<string> Persisted => _observations.Persisted;

    /// <summary>
    /// Versuchte Schreibzugriffe auf den Einstiegsmarker, auch wenn sie scheitern.
    /// Er wird nach angenommener Sprachantwort gesetzt, nicht nach Stille, Abbruch oder Pause.
    /// </summary>
    public IReadOnlyList<string> MarkedAsHeard => _observations.MarkedAsHeard;

    /// <summary>
    /// Aufrufe der Aufnahmeanzeige in ihrer Reihenfolge: leaseTaken, leaseReleased und acceptedCue.
    /// Die Freigabe bezeichnet einen Aufruf am Double, keinen beobachteten Abschlusston.
    /// </summary>
    public IReadOnlyList<string> MicrophoneEvents => _observations.MicrophoneEvents;

    public string SpokenText => string.Join(" ", Spoken.Select(segment => segment.Text));

    /// <param name="entryOfferHeardIsoCode">Gespeicherte Sprache des Einstiegsmarkers; null wählt den Erstkontakt.</param>
    public static SessionEntryLanguageOfferTurnHarness Create(
        bool enabled,
        IReadOnlyList<string?>? transcripts = null,
        string? entryOfferHeardIsoCode = null)
        => Create(enabled, new SimulatedInput(transcripts), new SimulatedSettings(entryOfferHeardIsoCode));

    public static SessionEntryLanguageOfferTurnHarness Create(
        bool enabled,
        SimulatedInput input,
        SimulatedSettings? settings = null)
    {
        var observations = new Observations();
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedIsoCode("de");
        userLanguageState.SetSelectedPolitenessLevel(PolitenessLevel.Formal);

        var settingsWorkflow = (settings ?? new SimulatedSettings()).CreateWorkflow(observations);
        var dependencies = new SessionEntryLanguageOfferDependencies(
            userLanguageState,
            settingsWorkflow,
            observations.CreateTextToSpeechPlayer(),
            observations.CreateRecordingIndicator(),
            input.CaptureClient,
            input.SpeechClient,
            new SpeechRecognitionWorker(input.Recognition),
            // Der echte Modelladapter liefert das produktive Abbruchvokabular statt einer separat gepflegten Testliste.
            new Sprechen.VoiceAssistant.Services.VoiceCommandCatalogCancelVocabulary(),
            observations.Logged,
            Mock.Of<IEvaluationSessionTelemetry>());

        return new SessionEntryLanguageOfferTurnHarness(enabled, dependencies, input, observations);
    }

    internal sealed class SimulatedInput
    {
        /// <param name="transcripts">Skript für die erste Erkennung auf jeder vorbereiteten Stufe.</param>
        /// <param name="recogniserFailsOnRung">Erkennungsfehler auf der angegebenen, ab 1 gezählten Stufe.</param>
        /// <param name="captureSessionFailure">Klassifizierter Mikrofonzugriffsfehler bei der Vorbereitung.</param>
        public SimulatedInput(
            IReadOnlyList<string?>? transcripts = null,
            int? recogniserFailsOnRung = null,
            MicrophoneAcquisitionFailureCode? captureSessionFailure = null)
        {
            // Je Eintrag werden eine Aufnahme und das Ergebnis der ersten Erkennung vorbereitet.
            // Zweiterkennungen derselben Aufnahme werden separat über Recognition skriptiert.
            SpeechClient = new QueuedSpeechInputClient();
            var rung = 0;
            foreach (var transcript in transcripts ?? [])
            {
                rung++;
                // Auch für simulierte Stille wird eine Aufnahme bereitgestellt: null bedeutet
                // NoSpeechDetectedException, keinen fehlgeschlagenen Mikrofonstart. Die vorbereiteten
                // Aufnahmen vermeiden das Abwarten echter Antwortfenster.
                SpeechClient
                    .Queue.EnqueueRecordingAsync(new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, [new byte[] { 1, 2 }]))
                    .AsTask()
                    .GetAwaiter()
                    .GetResult();

                if (rung == recogniserFailsOnRung)
                {
                    SpeechClient.Queue.EnqueueSpeechToTextException(new InvalidOperationException("recogniser down"));
                    continue;
                }

                if (transcript is null)
                {
                    SpeechClient.Queue.EnqueueNoSpeechDetected();
                    continue;
                }

                SpeechClient.Queue.EnqueueTranscript(transcript);
            }

            Recognition = new SessionEntrySecondHearingSpeechClient(SpeechClient);
            CaptureClient = SpeechClient;
            if (captureSessionFailure is { } failureCode)
            {
                var unavailableCapture = new Mock<ISpeechCaptureClient>(MockBehavior.Strict);
                unavailableCapture
                    .Setup(client => client.EnsureCaptureSessionReadyAsync(It.IsAny<CancellationToken>()))
                    .ThrowsAsync(new MicrophoneAcquisitionException(failureCode));
                CaptureClient = unavailableCapture.Object;
            }
        }

        public QueuedSpeechInputClient SpeechClient { get; }

        public SessionEntrySecondHearingSpeechClient Recognition { get; }

        public ISpeechCaptureClient CaptureClient { get; }
    }

    /// <param name="EntryOfferHeardIsoCode">Gespeicherte Sprache des Einstiegsmarkers; null wählt den Erstkontakt.</param>
    /// <param name="StoreIsUnreadable">Lässt das Markerlesen fehlschlagen, um das längere Ersatzfenster zu prüfen.</param>
    /// <param name="PersistedIsoCodeOverride">Sprachcode in der Antwort eines erfolgreichen Speicherns.</param>
    /// <param name="SavingTheLanguageFails">Lässt das Sprachspeichern nach Aufzeichnung des Versuchs fehlschlagen.</param>
    /// <param name="SavingTheMarkerFails">Lässt das Markerschreiben ohne Änderung des gespeicherten Markers fehlschlagen.</param>
    internal sealed record SimulatedSettings(
        string? EntryOfferHeardIsoCode = null,
        bool StoreIsUnreadable = false,
        string? PersistedIsoCodeOverride = null,
        bool SavingTheLanguageFails = false,
        bool SavingTheMarkerFails = false)
    {
        internal IUserLanguageSettingsWorkflow CreateWorkflow(Observations observations)
        {
            var heardIn = EntryOfferHeardIsoCode;
            var settingsWorkflow = new Mock<IUserLanguageSettingsWorkflow>(MockBehavior.Strict);
            settingsWorkflow
                .Setup(w => w.SaveSelectedLanguageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns<string, CancellationToken>((isoCode, _) =>
                {
                    observations.Persisted.Add(isoCode);
                    return SavingTheLanguageFails
                        ? throw new InvalidOperationException("storage unavailable")
                        : ValueTask.FromResult(
                            new UserLanguageSettings(PersistedIsoCodeOverride ?? isoCode, PolitenessLevel.Formal, heardIn));
                });
            settingsWorkflow
                .Setup(w => w.ReadEntryOfferHeardIsoCodeAsync(It.IsAny<CancellationToken>()))
                .Returns(() => StoreIsUnreadable
                    ? throw new InvalidOperationException("storage unavailable")
                    : ValueTask.FromResult(heardIn));
            settingsWorkflow
                .Setup(w => w.SaveEntryOfferHeardAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns<string, CancellationToken>((isoCode, _) =>
                {
                    // Erfolgreiches Schreiben verändert den gemeinsamen Markerstand; nur den Versuch
                    // aufzuzeichnen würde die Folgesitzung weiterhin als Erstkontakt behandeln.
                    observations.MarkedAsHeard.Add(isoCode);
                    if (SavingTheMarkerFails)
                    {
                        throw new InvalidOperationException("storage unavailable");
                    }

                    heardIn = isoCode;
                    return ValueTask.CompletedTask;
                });

            return settingsWorkflow.Object;
        }
    }

    internal sealed class Observations
    {
        public StructuredCapturingLogger<SessionEntryLanguageOfferTurn> Logged { get; } = new();

        public List<SpokenSegment> Spoken { get; } = [];

        public List<string> Persisted { get; } = [];

        public List<string> MarkedAsHeard { get; } = [];

        public List<string> MicrophoneEvents { get; } = [];

        public ITextToSpeechPlayer CreateTextToSpeechPlayer()
        {
            var textToSpeech = new Mock<ITextToSpeechPlayer>(MockBehavior.Loose);
            textToSpeech
                .Setup(p => p.SpeakAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns<string, string, CancellationToken>((text, isoCode, _) =>
                {
                    Spoken.Add(new SpokenSegment(text, isoCode));
                    return Task.CompletedTask;
                });

            return textToSpeech.Object;
        }

        public ISpeechCaptureRecordingIndicator CreateRecordingIndicator()
        {
            var indicator = new Mock<ISpeechCaptureRecordingIndicator>(MockBehavior.Loose);
            indicator
                .Setup(i => i.BeginRecordingAsync())
                .Returns(() =>
                {
                    MicrophoneEvents.Add("leaseTaken");
                    var release = new Mock<IAsyncDisposable>();
                    release
                        .Setup(r => r.DisposeAsync())
                        .Returns(() =>
                        {
                            MicrophoneEvents.Add("leaseReleased");
                            return ValueTask.CompletedTask;
                        });
                    return ValueTask.FromResult(release.Object);
                });
            indicator
                .Setup(i => i.PlayInputAcceptedCueAsync(It.IsAny<CancellationToken>()))
                .Returns(() =>
                {
                    MicrophoneEvents.Add("acceptedCue");
                    return ValueTask.CompletedTask;
                });

            return indicator.Object;
        }
    }
}
