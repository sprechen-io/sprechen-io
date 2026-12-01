using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.State;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SessionEntryTestTimeout;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft den Sitzungsstart und den erneuten Einstieg nach einem Abbruch.
/// </summary>
[Collection(nameof(SessionEntryCancelTests))]
public sealed class SessionEntryCancelStartTests
{
    // Der strikte Host erlaubt keinen Start. Der Einstellungszugang erlaubt initiales
    // Speichern und Markerlesen, aber keinen Markerschreibzugriff. Die gespeicherten
    // Werte unterscheiden die Initialisierung von zusätzlichen Einstiegsänderungen.
    [Theory]
    [InlineData("de", "abbrechen")]
    [InlineData("en", "cancel")]
    public async Task StartAsync_WhenTheKeepRungHearsTheSessionLanguagesCancelWord_StartsNothingAndPersistsNothing(
        string isoCode,
        string cancelWord)
    {
        var userLanguageState = CreateFormalLanguageState(isoCode);

        var persisted = new List<string>();
        var settingsWorkflow = new Mock<IUserLanguageSettingsWorkflow>(MockBehavior.Strict);
        settingsWorkflow
            .Setup(w => w.ReadEntryOfferHeardIsoCodeAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.FromResult<string?>(null));
        settingsWorkflow
            .Setup(w => w.SaveSelectedLanguageAsync(isoCode, It.IsAny<CancellationToken>()))
            .Returns<string, CancellationToken>((saved, _) =>
            {
                persisted.Add(saved);
                return ValueTask.FromResult(new UserLanguageSettings(saved, PolitenessLevel.Formal));
            });

        var host = new Mock<IDialogHost<SpeechAssistantEvent>>(MockBehavior.Strict);

        var spoken = new List<string>();
        var textToSpeech = new Mock<ITextToSpeechPlayer>(MockBehavior.Loose);
        textToSpeech
            .Setup(p => p.SpeakAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns<string, string, CancellationToken>((text, _, _) =>
            {
                spoken.Add(text);
                return Task.CompletedTask;
            });

        var queued = new QueuedSpeechInputClient();
        await EnqueueCancelAsync(queued, cancelWord);

        // Vorbereitete Stille für weitere Angebote lässt einen verschluckten Abbruch sichtbar werden, ohne echte Antwortfenster abzuwarten.
        foreach (var _ in SessionEntryLanguageOfferTurnHarness.SilenceOnEveryRung().Skip(1))
        {
            await queued.Queue.EnqueueRecordingAsync(new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, [new byte[] { 1, 2 }]));
            queued.Queue.EnqueueNoSpeechDetected();
        }

        await using var service = CreateService(userLanguageState, settingsWorkflow.Object, queued, textToSpeech.Object, host.Object);
        await service.StartAsync(CancellationToken.None).AsTask().WaitAsync(TimeSpan.FromSeconds(30));

        // Nur die initiale Sprachspeicherung bleibt erlaubt. Die aufgezeichneten Ansagen
        // müssen Einstiegsfrage und Abbruchbestätigung enthalten, keine anschließende Einrichtung.
        Assert.Equal([isoCode], persisted);
        Assert.Equal(2, spoken.Count);
        Assert.Equal(
            SessionLanguageOfferPromptTextResolver.GetCancelledSegment(isoCode, PolitenessLevel.Formal).Text,
            spoken[1]);
    }

    // Dieselbe Instanz muss nach Abbruch erneut die Einstiegsfrage stellen. Erst die
    // anschließend bestätigte Antwort darf den Marker schreiben.
    [Fact]
    public async Task DecideLanguageAsync_AfterASpokenCancel_TheNextStartAsksTheLadderAgain()
    {
        var harness = SessionEntryLanguageOfferTurnHarness.Create(
            enabled: true,
            transcripts: ["abbrechen", "Deutsch"]);

        var cancelled = await harness.Turn.DecideLanguageAsync("de", Deadline());
        Assert.True(cancelled.Cancelled);
        Assert.Empty(harness.MarkedAsHeard);

        var second = await harness.Turn.DecideLanguageAsync("de", Deadline());

        Assert.Equal(SessionEntryOutcome.ContinueIn("de"), second);
        Assert.Equal(["de"], harness.MarkedAsHeard);
    }

    // Auch eine fehlgeschlagene Abbruchbestätigung darf keinen Start oder Marker auslösen.
    // Ihr tatsächlicher Ausgabeversuch wird geprüft, damit ein ganz unterlassener Aufruf nicht genügt.
    [Fact]
    public async Task StartAsync_WhenTheAcknowledgmentCannotBeSpoken_TheCancelStillStandsAndNothingStarts()
    {
        var userLanguageState = CreateFormalLanguageState("de");

        var settingsWorkflow = new Mock<IUserLanguageSettingsWorkflow>(MockBehavior.Strict);
        settingsWorkflow
            .Setup(w => w.ReadEntryOfferHeardIsoCodeAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.FromResult<string?>(null));
        settingsWorkflow
            .Setup(w => w.SaveSelectedLanguageAsync("de", It.IsAny<CancellationToken>()))
            .Returns(ValueTask.FromResult(new UserLanguageSettings("de", PolitenessLevel.Formal)));

        var host = new Mock<IDialogHost<SpeechAssistantEvent>>(MockBehavior.Strict);

        var acknowledgmentText = SessionLanguageOfferPromptTextResolver
            .GetCancelledSegment("de", PolitenessLevel.Formal)
            .Text;
        var textToSpeech = new Mock<ITextToSpeechPlayer>(MockBehavior.Loose);
        textToSpeech
            .Setup(p => p.SpeakAsync(acknowledgmentText, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("voice unavailable"));
        textToSpeech
            .Setup(p => p.SpeakAsync(It.Is<string>(text => text != acknowledgmentText), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var queued = new QueuedSpeechInputClient();
        await EnqueueCancelAsync(queued, "abbrechen");

        await using var service = CreateService(userLanguageState, settingsWorkflow.Object, queued, textToSpeech.Object, host.Object);
        var outcome = await service.StartAsync(CancellationToken.None).AsTask().WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Equal(SpeechAssistantStartOutcome.CancelledAtEntry, outcome);
        textToSpeech.Verify(
            p => p.SpeakAsync(acknowledgmentText, It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static UserLanguageState CreateFormalLanguageState(string isoCode)
    {
        var state = new UserLanguageState();
        state.SetSelectedIsoCode(isoCode);
        state.SetSelectedPolitenessLevel(PolitenessLevel.Formal);
        return state;
    }

    private static async Task EnqueueCancelAsync(QueuedSpeechInputClient queued, string cancelWord)
    {
        await queued.Queue.EnqueueRecordingAsync(new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, [new byte[] { 1, 2 }]));
        queued.Queue.EnqueueTranscript(cancelWord);
    }

    private static SpeechAssistantService CreateService(
        UserLanguageState state,
        IUserLanguageSettingsWorkflow settingsWorkflow,
        QueuedSpeechInputClient queued,
        ITextToSpeechPlayer textToSpeech,
        IDialogHost<SpeechAssistantEvent> host)
    {
        var context = SessionEntryStartTestSetup.CreateContext(
            SessionEntryStartTestSetup.CreateSignals(),
            SpeechAssistantContextTestFactory.CreateSetup(state, settingsWorkflow),
            new(queued, queued, queued),
            textToSpeech);
        return new SpeechAssistantService(context, () => host);
    }
}
