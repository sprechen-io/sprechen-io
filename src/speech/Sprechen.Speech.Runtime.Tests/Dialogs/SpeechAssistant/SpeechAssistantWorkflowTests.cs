using Moq;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using Sprechen.Speech.State;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SpeechAssistantWorkflowFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SpeechAssistantWorkflowTests))]
public sealed class SpeechAssistantWorkflowTests
{
    [Fact]
    public async Task Workflow_WhenWakeWordAndCommandShareUtterance_InvokesFormsCatalogDialogWithSeedTranscript()
    {
        var speechClient = new ScriptedSpeechInputClient();
        await EnqueueUtteranceAsync(speechClient, "Okay Alpha");

        var dialogs = new SpeechAssistantWorkflowCatalog();
        dialogs.ExpectSeededSelection(
            FormsCatalogDialogResult.Selected("test-app", "alpha", 1, "test-form"));
        dialogs.ExpectVoiceCommandSubmission("de");

        var fixture = new SpeechAssistantWorkflowFixture
        {
            Catalog = dialogs.Catalog.Object,
            VoiceCommand = dialogs.VoiceCommand.Object
        };
        var context = fixture.CreateContext(speechClient);

        await using var host = DialogHostFactory.Create<SpeechAssistantEvent>();
        await host.StartAsync(CreateFlow(context), CancellationToken.None);

        await host.DispatchToActiveAsync(new SpeechAssistantLanguageSelectedEvent("de"), DispatchMode.Interrupt, CancellationToken.None);

        await dialogs.CatalogCalled.WaitAsync(TimeSpan.FromSeconds(2));
        await dialogs.VoiceCommandCalled.WaitAsync(TimeSpan.FromSeconds(2));

        dialogs.Catalog.VerifyAll();
        dialogs.VoiceCommand.VerifyAll();
        Assert.True(speechClient.RecordCallCount >= 1);
        Assert.True(speechClient.SpeechToTextCallCount >= 1);

        Assert.Equal(SpeechCaptureMode.ActivationListening, speechClient.RecordModes[0]);
    }

    [Fact]
    public async Task Workflow_WhenWakeWordDetectedWithoutCommand_OpensFormsCatalogAnnouncementWithoutGenericInvitation()
    {
        var speechClient = new ScriptedSpeechInputClient();
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(CreateUtterance()));
        await speechClient.Script.EnqueueRecordStepAsync(async cancellationToken =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return CreateUtterance();
        });
        speechClient.Script.EnqueueTranscript("Okay");
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();

        // Ein reines Aktivierungswort öffnet den Katalog ohne vorweggenommenes Transkript.
        // Der Dialog übernimmt Ankündigung und weitere Aufnahme; die Steuerung ergänzt keine allgemeine Einladung.
        var dialogs = new SpeechAssistantWorkflowCatalog();
        dialogs.ExpectAnnouncementSelection();
        dialogs.ExpectVoiceCommandSubmission("de");

        var fixture = new SpeechAssistantWorkflowFixture
        {
            TextToSpeech = textToSpeechPlayer,
            Catalog = dialogs.Catalog.Object,
            VoiceCommand = dialogs.VoiceCommand.Object
        };
        var context = fixture.CreateContext(speechClient);

        await using var host = DialogHostFactory.Create<SpeechAssistantEvent>();
        await host.StartAsync(CreateFlow(context), CancellationToken.None);

        await host.DispatchToActiveAsync(new SpeechAssistantLanguageSelectedEvent("de"), DispatchMode.Interrupt, CancellationToken.None);

        await dialogs.CatalogCalled.WaitAsync(TimeSpan.FromSeconds(2));
        await dialogs.VoiceCommandCalled.WaitAsync(TimeSpan.FromSeconds(2));

        dialogs.Catalog.VerifyAll();
        dialogs.VoiceCommand.VerifyAll();
        Assert.True(speechClient.RecordCallCount >= 1);
        Assert.True(speechClient.SpeechToTextCallCount >= 1);
        Assert.Equal(SpeechCaptureMode.ActivationListening, speechClient.RecordModes[0]);
        Assert.DoesNotContain(
            textToSpeechPlayer.Calls,
            call => call.Text == "Wie kann ich helfen?");
    }

    [Fact]
    public async Task Workflow_WhenCatalogChangesLanguage_ContinuesVoiceCommandWithTheEffectiveIsoCode()
    {
        var speechClient = new ScriptedSpeechInputClient();
        await EnqueueUtteranceAsync(speechClient, "Okay Alpha");

        var dialogs = new SpeechAssistantWorkflowCatalog();
        dialogs.ExpectSeededSelection(
            FormsCatalogDialogResult.Selected("test-app", "alpha", 1, "test-form", "en"));
        dialogs.ExpectVoiceCommandSubmission("en");

        var fixture = new SpeechAssistantWorkflowFixture
        {
            Catalog = dialogs.Catalog.Object,
            VoiceCommand = dialogs.VoiceCommand.Object
        };
        var context = fixture.CreateContext(speechClient);

        await using var host = DialogHostFactory.Create<SpeechAssistantEvent>();
        await host.StartAsync(CreateFlow(context), CancellationToken.None);

        await host.DispatchToActiveAsync(new SpeechAssistantLanguageSelectedEvent("de"), DispatchMode.Interrupt, CancellationToken.None);

        await dialogs.CatalogCalled.WaitAsync(TimeSpan.FromSeconds(2));
        await dialogs.VoiceCommandCalled.WaitAsync(TimeSpan.FromSeconds(2));

        dialogs.Catalog.VerifyAll();
        dialogs.VoiceCommand.VerifyAll();
    }

    [Fact]
    public async Task Workflow_WhenArmedAndNoWakeWord_DoesNotInvokeVoiceCommandDialog()
    {
        var speechClient = new QueuedSpeechInputClient();
        await speechClient.Queue.EnqueueRecordingAsync(CreateUtterance());
        await speechClient.Queue.EnqueueRecordingAsync(CreateUtterance());

        speechClient.Queue.EnqueueTranscript("ja");
        speechClient.Queue.EnqueueTranscript("nein");

        var voiceCommandDialog = new Mock<IVoiceCommandDialog>(MockBehavior.Strict);

        var fixture = new SpeechAssistantWorkflowFixture { VoiceCommand = voiceCommandDialog.Object };
        var context = fixture.CreateContext(speechClient);

        var initialState = SpeechAssistantState.Initial with { Phase = SpeechAssistantPhase.Completed, SelectedIsoCode = "de" };

        await using var host = DialogHostFactory.Create<SpeechAssistantEvent>();
        await host.StartAsync(CreateFlow(context, initialState), CancellationToken.None);

        await host.DispatchToActiveAsync(new SpeechAssistantReturnToArmedEvent(), DispatchMode.Interrupt, CancellationToken.None);

        await speechClient.WaitForRecordCallCountAsync(2, TimeSpan.FromSeconds(2));

        voiceCommandDialog.Verify(
            dialog => dialog.ExecuteAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<SpeechAssistantApplicationSessionState>(),
                It.IsAny<IReadOnlyDictionary<string, string>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }
}

[CollectionDefinition(nameof(SpeechAssistantWorkflowTests))]
public sealed class SpeechAssistantWorkflowCollection
{
}
