using System.Collections.Immutable;
using Moq;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using Sprechen.Speech.State;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogEffectTestFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogLaunchScript;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class RunFormSelectionDialogEffectCallerCancellationTests
{
    [Fact]
    public async Task ExecuteAsync_WhenCallerCancelsDuringDialog_PropagatesCallerCancellation()
    {
        const string correlationId = "selection";
        using var caller = new CancellationTokenSource();
        var callerToken = caller.Token;
        var dialogStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var dialogResult = new TaskCompletionSource<FormSelectionDialogResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var dialog = new Mock<IFormSelectionDialog>(MockBehavior.Strict);
        dialog.Setup(selection => selection.ExecuteAsync(
                SelectedIsoCode, SelectedApplicationId, correlationId, It.IsAny<IReadOnlyCollection<string>>(), callerToken))
            .Returns((string _, string _, string _, IReadOnlyCollection<string> _, CancellationToken token) =>
            {
                var pendingResult = dialogResult.Task.WaitAsync(token);
                dialogStarted.SetResult();
                return pendingResult;
            });

        var dispatcher = new Mock<IEventDispatcher<SpeechAssistantEvent>>(MockBehavior.Strict);
        var messageBus = new Mock<IClientMessageBus>(MockBehavior.Strict);
        var trace = new RecordingSpeechAssistantTrace();
        var context = CreateContext(dialog.Object, messageBus: messageBus.Object, trace: trace);
        var effect = new RunFormSelectionDialogEffect(SelectedIsoCode, SelectedApplicationId, correlationId, ImmutableHashSet<string>.Empty);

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
