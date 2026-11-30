using Moq;
using System.Collections.Immutable;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class RunFormSelectionDialogEffectCancellationTests
{
    [Fact]
    public async Task ExecuteAsync_WhenUserCancels_TracesReasonAndEnqueuesCancellation()
    {
        const string correlationId = "form-selection";
        var completedFormIds = ImmutableHashSet<string>.Empty;
        var trace = new RecordingSpeechAssistantTrace();
        var formSelectionDialog = new Mock<IFormSelectionDialog>(MockBehavior.Strict);
        formSelectionDialog
            .Setup(dialog => dialog.ExecuteAsync("de", "app.alpha", correlationId, completedFormIds, CancellationToken.None))
            .ReturnsAsync(FormSelectionDialogResult.Cancelled(DialogCancellationReason.UserCancelled));
        var messageBus = new Mock<IClientMessageBus>(MockBehavior.Strict);
        var context = RunFormSelectionDialogEffectTests.CreateContext(formSelectionDialog.Object, messageBus.Object, trace);
        var dispatcher = new Mock<IEventDispatcher<SpeechAssistantEvent>>(MockBehavior.Strict);
        dispatcher
            .Setup(d => d.DispatchAsync(
                It.IsAny<SpeechAssistantFormSelectionCancelledEvent>(),
                DispatchMode.Enqueue,
                CancellationToken.None))
            .Returns(ValueTask.CompletedTask)
            .Verifiable(Times.Once());
        var effect = new RunFormSelectionDialogEffect("de", "app.alpha", correlationId, completedFormIds);

        await effect.ExecuteAsync(context, dispatcher.Object, CancellationToken.None);

        Assert.Contains(
            new RecordedSpeechAssistantTraceEntry(
                correlationId,
                SpeechAssistantTraceScope.FormSelectionEffect,
                SpeechAssistantTraceLevel.Information,
                "Form selection dialog cancelled. reason=UserCancelled"),
            trace.Entries);
        dispatcher.Verify();
        messageBus.VerifyNoOtherCalls();
    }
}
