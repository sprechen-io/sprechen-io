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

        SpeechAssistantEvent? dispatchedEvent = null;
        var dispatcher = CreateDispatcher(@event => dispatchedEvent = @event);

        var effect = CreateFormSelectionEffect(SelectedApplicationId);
        await effect.ExecuteAsync(CreateContext(formSelectionDialog.Object, messageBus: messageBus.Object), dispatcher.Object, CancellationToken.None);

        Assert.IsType<SpeechAssistantFormSelectionCancelledEvent>(dispatchedEvent);
        formSelectionDialog.VerifyAll();
        messageBus.VerifyAll();
        dispatcher.VerifyAll();
    }

    [Fact]
    public async Task ExecuteAsync_WhenApplicationIdIsMissing_PublishesFailureAndCancelsSelection()
    {
        var formSelectionDialog = new Mock<IFormSelectionDialog>(MockBehavior.Strict);
        var messageBus = ExpectFailurePublication(
            SpeechErrorCode.FormSelectionDialogFailed, "Form selection dialog failed.");

        SpeechAssistantEvent? dispatchedEvent = null;
        var dispatcher = CreateDispatcher(@event => dispatchedEvent = @event);

        var effect = CreateFormSelectionEffect(null);
        await effect.ExecuteAsync(CreateContext(formSelectionDialog.Object, messageBus: messageBus.Object), dispatcher.Object, CancellationToken.None);

        Assert.IsType<SpeechAssistantFormSelectionCancelledEvent>(dispatchedEvent);
        formSelectionDialog.VerifyNoOtherCalls();
        messageBus.VerifyAll();
        dispatcher.VerifyAll();
    }
}
