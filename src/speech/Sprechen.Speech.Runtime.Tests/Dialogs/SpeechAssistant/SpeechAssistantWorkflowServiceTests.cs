using Moq;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SpeechAssistantWorkflowFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SpeechAssistantWorkflowTests))]
public sealed class SpeechAssistantWorkflowServiceTests
{
    [Fact]
    public async Task Workflow_WhenServiceStarted_RunsWakeWordVoiceCommand()
    {
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedIsoCode("de");

        var workflow = new Mock<IUserLanguageSettingsWorkflow>(MockBehavior.Strict);
        workflow
            .Setup(owner => owner.SaveSelectedLanguageAsync("de", It.IsAny<CancellationToken>()))
            .Returns((string? isoCode, CancellationToken _) =>
            {
                userLanguageState.SetSelectedIsoCode(isoCode!);
                return ValueTask.FromResult(new UserLanguageSettings(isoCode!, userLanguageState.SelectedPolitenessLevel));
            });

        var speechClient = new ScriptedSpeechInputClient();
        // Der echte Sitzungsstart verbraucht zuerst eine Antwort auf die Sprachfrage.
        // Deutsch nimmt diese erste Frage an; Nein würde weitere Fragen verlangen, für die hier keine Antworten vorbereitet sind.
        await EnqueueUtteranceAsync(speechClient, "Deutsch");

        await EnqueueUtteranceAsync(speechClient, "Okay Alpha");

        var dialogs = new SpeechAssistantWorkflowCatalog();
        dialogs.ExpectSeededSelection(
            FormsCatalogDialogResult.Selected("test-app", "alpha", 1, "test-form"));
        dialogs.ExpectVoiceCommandSubmission("de");

        var fixture = new SpeechAssistantWorkflowFixture
        {
            LanguageState = userLanguageState,
            LanguageSettings = workflow.Object,
            Catalog = dialogs.Catalog.Object,
            VoiceCommand = dialogs.VoiceCommand.Object
        };
        var context = fixture.CreateContext(speechClient);

        await using var service = new SpeechAssistantService(context);

        // Das Warten auf den Sitzungsstart ist auf zehn Sekunden begrenzt.
        await service.StartAsync(CancellationToken.None).AsTask().WaitAsync(TimeSpan.FromSeconds(10));

        await dialogs.CatalogCalled.WaitAsync(TimeSpan.FromSeconds(2));
        await dialogs.VoiceCommandCalled.WaitAsync(TimeSpan.FromSeconds(2));

        workflow.VerifyAll();
        dialogs.Catalog.VerifyAll();
        dialogs.VoiceCommand.VerifyAll();
        Assert.True(speechClient.RecordCallCount >= 1);
        Assert.True(speechClient.SpeechToTextCallCount >= 1);
        // Die Folge wird vollständig geprüft: zuerst ShortConfirmation für die Sprachwahl, danach ActivationListening. Ein Filter würde Änderungen am Einstieg verbergen.
        Assert.Equal(SpeechCaptureMode.ShortConfirmation, speechClient.RecordModes[0]);
        Assert.Equal(SpeechCaptureMode.ActivationListening, speechClient.RecordModes[1]);
    }

    [Fact]
    public async Task Workflow_WhenStartedAndToggled_PausesAndResumesWakeWordListener()
    {
        var firstRecordStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstRecordCancelled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondRecordStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var speechClient = new ScriptedSpeechInputClient();
        // Vor der Aktivierung beantwortet Deutsch die erste Sprachfrage. Die weiteren
        // vorbereiteten Aufnahmen gehören dadurch zum Aktivierungsablauf.
        await EnqueueUtteranceAsync(speechClient, "Deutsch");

        await speechClient.Script.EnqueueRecordStepAsync(async cancellationToken =>
        {
            firstRecordStarted.TrySetResult(true);
            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                firstRecordCancelled.TrySetResult(true);
                throw;
            }

            return CreateUtterance();
        });
        await speechClient.Script.EnqueueRecordStepAsync(async cancellationToken =>
        {
            secondRecordStarted.TrySetResult(true);
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return CreateUtterance();
        });

        // Deutsch ausdrücklich setzen, damit die vorbereitete Antwort zur ersten Frage passt.
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedIsoCode("de");

        var fixture = new SpeechAssistantWorkflowFixture { LanguageState = userLanguageState };
        var context = fixture.CreateContext(speechClient);

        await using var service = new SpeechAssistantService(context);

        // Das Warten auf den Sitzungsstart ist auf zehn Sekunden begrenzt.
        await service.StartAsync(CancellationToken.None).AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        await firstRecordStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));

        var pausedState = await service.ToggleVoiceInputAsync(CancellationToken.None);

        Assert.Equal(SpeechAssistantActivationState.Paused, pausedState);
        await firstRecordCancelled.Task.WaitAsync(TimeSpan.FromSeconds(2));

        var resumedState = await service.ToggleVoiceInputAsync(CancellationToken.None);

        Assert.Equal(SpeechAssistantActivationState.Ready, resumedState);
        await secondRecordStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));

        // Das Antwortfenster des Einstiegs muss vor den beiden Aktivierungsaufnahmen liegen.
        Assert.Equal(SpeechCaptureMode.ShortConfirmation, speechClient.RecordModes[0]);
        Assert.Equal(
            [SpeechCaptureMode.ActivationListening, SpeechCaptureMode.ActivationListening],
            speechClient.RecordModes.Skip(1).Take(2).ToArray());
    }
}
