using Moq;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogEffectTestFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogLaunchScript;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class RunFormsCatalogDialogEffectTests
{
    [Fact]
    public async Task ExecuteAsync_WhenInitialTranscriptProvided_PreservesConfidenceInSeededCatalogOverload()
    {
        var catalogDialog = new Mock<IFormsCatalogDialog>(MockBehavior.Strict);
        var seed = new SpeechTranscript("Alpha", ConfidencePercent: 93);
        ExpectSeededCatalog(catalogDialog, seed)
            .ReturnsAsync(FormsCatalogDialogResult.Selected("app.alpha", "Alpha", 1, "form-alpha", "en"));

        SpeechAssistantEvent? dispatchedEvent = null;
        var dispatcher = CreateDispatcher(@event => dispatchedEvent = @event);

        var effect = new RunFormsCatalogDialogEffect(SelectedIsoCode, seed);
        await effect.ExecuteAsync(CreateContext(catalogDialog: catalogDialog.Object), dispatcher.Object, CancellationToken.None);

        var selectedEvent = Assert.IsType<SpeechAssistantApplicationSelectedEvent>(dispatchedEvent);
        Assert.Equal("app.alpha", selectedEvent.ApplicationId);
        Assert.Equal("Alpha", selectedEvent.ApplicationName);
        Assert.Equal("en", selectedEvent.NormalizedEffectiveIsoCode);
        catalogDialog.VerifyAll();
    }

    [Fact]
    public async Task ExecuteAsync_WhenDialogCancelsAfterLanguageChange_DispatchesEffectiveIsoCode()
    {
        var catalogDialog = new Mock<IFormsCatalogDialog>(MockBehavior.Strict);
        ExpectCatalogAnnouncement(catalogDialog)
            .ReturnsAsync(FormsCatalogDialogResult.Cancelled(DialogCancellationReason.UserCancelled, "en"));

        SpeechAssistantEvent? dispatchedEvent = null;
        var dispatcher = CreateDispatcher(@event => dispatchedEvent = @event);

        var effect = new RunFormsCatalogDialogEffect(SelectedIsoCode);
        await effect.ExecuteAsync(CreateContext(catalogDialog: catalogDialog.Object), dispatcher.Object, CancellationToken.None);

        var cancelledEvent = Assert.IsType<SpeechAssistantApplicationSelectionCancelledEvent>(dispatchedEvent);
        Assert.Equal("en", cancelledEvent.NormalizedEffectiveIsoCode);
        catalogDialog.VerifyAll();
        dispatcher.VerifyAll();
    }

    [Fact]
    public async Task ExecuteAsync_WhenDialogThrows_PublishesFailureAndCancelsSelection()
    {
        var catalogDialog = new Mock<IFormsCatalogDialog>(MockBehavior.Strict);
        ExpectCatalogAnnouncement(catalogDialog)
            .ThrowsAsync(new InvalidOperationException("boom"));

        var messageBus = ExpectFailurePublication(
            SpeechErrorCode.ApplicationCatalogDialogFailed, "Application catalog dialog failed.");

        SpeechAssistantEvent? dispatchedEvent = null;
        var dispatcher = CreateDispatcher(@event => dispatchedEvent = @event);

        var effect = new RunFormsCatalogDialogEffect(SelectedIsoCode);
        await effect.ExecuteAsync(CreateContext(catalogDialog: catalogDialog.Object, messageBus: messageBus.Object), dispatcher.Object, CancellationToken.None);

        Assert.IsType<SpeechAssistantApplicationSelectionCancelledEvent>(dispatchedEvent);
        catalogDialog.VerifyAll();
        messageBus.VerifyAll();
        dispatcher.VerifyAll();
    }

    [Fact]
    public async Task ExecuteAsync_WhenIsoCodeIsInvalid_PublishesFailureAndCancelsSelection()
    {
        var catalogDialog = new Mock<IFormsCatalogDialog>(MockBehavior.Strict);
        var messageBus = ExpectFailurePublication(
            SpeechErrorCode.ApplicationCatalogDialogFailed, "Application catalog dialog failed.");

        SpeechAssistantEvent? dispatchedEvent = null;
        var dispatcher = CreateDispatcher(@event => dispatchedEvent = @event);

        var effect = new RunFormsCatalogDialogEffect("german");
        await effect.ExecuteAsync(CreateContext(catalogDialog: catalogDialog.Object, messageBus: messageBus.Object), dispatcher.Object, CancellationToken.None);

        Assert.IsType<SpeechAssistantApplicationSelectionCancelledEvent>(dispatchedEvent);
        catalogDialog.VerifyNoOtherCalls();
        messageBus.VerifyAll();
        dispatcher.VerifyAll();
    }
}
