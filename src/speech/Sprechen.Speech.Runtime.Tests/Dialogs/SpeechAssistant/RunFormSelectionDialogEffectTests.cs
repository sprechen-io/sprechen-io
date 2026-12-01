using Moq;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogEffectTestFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogLaunchScript;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class RunFormSelectionDialogEffectTests
{
    [Fact]
    public async Task ExecuteAsync_WhenDialogThrows_PublishesFailureAndCancelsSelection()
    {
        var formSelectionDialog = new Mock<IFormSelectionDialog>(MockBehavior.Strict);
        formSelectionDialog
            .Setup(dialog => dialog.ExecuteAsync(
                SelectedIsoCode,
                SelectedApplicationId,
                It.IsAny<string>(),
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"));

        var messageBus = ExpectFailurePublication(
            SpeechErrorCode.FormSelectionDialogFailed, "Form selection dialog failed.");

        var dispatch = new EnqueuedEventCapture();

        var effect = CreateFormSelectionEffect(SelectedApplicationId);
        await effect.ExecuteAsync(CreateContext(formSelectionDialog.Object, messageBus: messageBus.Object), dispatch.Dispatcher.Object, CancellationToken.None);

        Assert.IsType<SpeechAssistantFormSelectionCancelledEvent>(dispatch.Event);
        formSelectionDialog.VerifyAll();
        messageBus.VerifyAll();
        dispatch.Dispatcher.VerifyAll();
    }

    [Fact]
    public async Task ExecuteAsync_WhenApplicationIdIsMissing_PublishesFailureAndCancelsSelection()
    {
        var formSelectionDialog = new Mock<IFormSelectionDialog>(MockBehavior.Strict);
        var messageBus = ExpectFailurePublication(
            SpeechErrorCode.FormSelectionDialogFailed, "Form selection dialog failed.");

        var dispatch = new EnqueuedEventCapture();

        var effect = CreateFormSelectionEffect(null);
        await effect.ExecuteAsync(CreateContext(formSelectionDialog.Object, messageBus: messageBus.Object), dispatch.Dispatcher.Object, CancellationToken.None);

        Assert.IsType<SpeechAssistantFormSelectionCancelledEvent>(dispatch.Event);
        formSelectionDialog.VerifyNoOtherCalls();
        messageBus.VerifyAll();
        dispatch.Dispatcher.VerifyAll();
    }
}
