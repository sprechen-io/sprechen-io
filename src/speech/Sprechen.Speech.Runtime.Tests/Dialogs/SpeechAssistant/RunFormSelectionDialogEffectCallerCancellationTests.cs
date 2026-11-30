using System.Collections.Immutable;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class RunFormSelectionDialogEffectCallerCancellationTests
{
    [Fact]
    public async Task ExecuteAsync_WhenCallerCancelsDuringDialog_PropagatesCallerCancellation()
    {
        using var caller = new CancellationTokenSource();
        var callerToken = caller.Token;
        var dialogStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var dialogResult = new TaskCompletionSource<FormSelectionDialogResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var dialog = new Mock<IFormSelectionDialog>(MockBehavior.Strict);
        dialog.Setup(selection => selection.ExecuteAsync(
                "de", "app.alpha", "selection", It.IsAny<IReadOnlyCollection<string>>(), callerToken))
            .Returns((string _, string _, string _, IReadOnlyCollection<string> _, CancellationToken token) =>
            {
                var pendingResult = dialogResult.Task.WaitAsync(token);
                dialogStarted.SetResult();
                return pendingResult;
            });

        var dispatcher = new Mock<IEventDispatcher<SpeechAssistantEvent>>(MockBehavior.Strict);
        var messageBus = new Mock<IClientMessageBus>(MockBehavior.Strict);
        var trace = new RecordingSpeechAssistantTrace();
        var context = SpeechAssistantContextTestFactory.Create(
            SpeechInteractionSignalsTestFactory.Create(messageBus.Object),
            SpeechAssistantContextTestFactory.CreateSetup(new UserLanguageState(), Mock.Of<IUserLanguageSettingsWorkflow>()),
            new(Mock.Of<ISpeechCaptureClient>(), null, Mock.Of<ISpeechRecognitionClient>()),
            new(new NoOpTextToSpeechPlayer(), new NoOpEarconPlayer()),
            SpeechAssistantContextTestFactory.CreateWakeDetection(new FixedWakeWordProvider(["Okay"])),
            SpeechAssistantContextTestFactory.CreateDialogs(
                new NoOpFormsCatalogDialog(), dialog.Object, new NoOpVoiceCommandDialog()),
            new(NullLogger<SpeechAssistantService>.Instance, trace));
        var effect = new RunFormSelectionDialogEffect("de", "app.alpha", "selection", ImmutableHashSet<string>.Empty);

        var execution = effect.ExecuteAsync(context, dispatcher.Object, callerToken).AsTask();
        Assert.Same(dialogStarted.Task, await Task.WhenAny(dialogStarted.Task, execution));
        Assert.False(execution.IsCompleted);

        caller.Cancel();

        var cancellation = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => execution);
        Assert.Equal(callerToken, cancellation.CancellationToken);
        dispatcher.VerifyNoOtherCalls();
        messageBus.VerifyNoOtherCalls();
        var start = Assert.Single(trace.Entries);
        Assert.Equal(SpeechAssistantTraceScope.FormSelectionEffect, start.Scope);
        Assert.Equal(SpeechAssistantTraceLevel.Information, start.Level);
    }
}
