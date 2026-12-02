using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Moq.Language.Flow;
using System.Collections.Immutable;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class RunVoiceCommandDialogEffectTests
{
    [Fact]
    public async Task ExecuteAsync_WhenIsoCodeIsMissing_PublishesFailureAndDispatchesAbandonedRecovery()
        => await AssertRejectedSelectionAsync(selectedIsoCode: null, selectedApplicationId: "test-app");

    [Fact]
    public async Task ExecuteAsync_WhenIsoCodeIsInvalid_PublishesFailureAndDispatchesAbandonedRecovery()
        => await AssertRejectedSelectionAsync(selectedIsoCode: "german", selectedApplicationId: "test-app");

    [Fact]
    public async Task ExecuteAsync_WhenApplicationIdIsMissing_PublishesFailureAndDispatchesContextFreeRecovery()
        => await AssertRejectedSelectionAsync(selectedIsoCode: "de", selectedApplicationId: null);

    [Fact]
    public async Task ExecuteAsync_WhenIsoCodeIsValid_InvokesDialog()
    {
        var fixture = new VoiceCommandEffectFixture();
        fixture
            .ExpectDialogExecution("de", "test-app")
            .ReturnsAsync(VoiceCommandLifecycleResults.Submitted(
                "test-app",
                "test-form",
                ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase)));

        await fixture.ExecuteAsync(selectedIsoCode: "de", selectedApplicationId: "test-app");

        fixture.Dialog.VerifyAll();
        var completedEvent = Assert.IsType<SpeechAssistantVoiceCommandCompletedEvent>(fixture.DispatchedEvent);
        Assert.True(completedEvent.Result.WasSubmitted);
        fixture.Dispatcher.VerifyAll();
    }

    [Fact]
    public async Task ExecuteAsync_WhenDialogThrows_PublishesFailure()
    {
        var fixture = new VoiceCommandEffectFixture();
        fixture
            .ExpectDialogExecution("de", "test-app")
            .ThrowsAsync(new InvalidOperationException("boom"));
        var messageBus = ExpectFailurePublication();

        await fixture.ExecuteAsync(selectedIsoCode: "de", selectedApplicationId: "test-app", messageBus);

        fixture.Dialog.VerifyAll();
        AssertVoiceCommandRecoveryEvent(fixture.DispatchedEvent, expectedApplicationId: "test-app");
        messageBus.VerifyAll();
        fixture.Dispatcher.VerifyAll();
    }

    private static async Task AssertRejectedSelectionAsync(string? selectedIsoCode, string? selectedApplicationId)
    {
        var fixture = new VoiceCommandEffectFixture();
        var messageBus = ExpectFailurePublication();

        await fixture.ExecuteAsync(selectedIsoCode, selectedApplicationId, messageBus);

        fixture.Dialog.VerifyNoOtherCalls();
        AssertVoiceCommandRecoveryEvent(fixture.DispatchedEvent, expectedApplicationId: selectedApplicationId);
        messageBus.VerifyAll();
        fixture.Dispatcher.VerifyAll();
    }

    private static Mock<IClientMessageBus> ExpectFailurePublication()
        => SelectionDialogEffectTestFixture.ExpectFailurePublication(
            SpeechErrorCode.VoiceCommandDialogFailed, "Voice command dialog failed.");

    private static void AssertVoiceCommandRecoveryEvent(
        SpeechAssistantEvent? dispatchedEvent,
        string? expectedApplicationId)
    {
        var completedEvent = Assert.IsType<SpeechAssistantVoiceCommandCompletedEvent>(dispatchedEvent);
        Assert.True(completedEvent.Result.WasAbandoned);
        Assert.Equal(expectedApplicationId, completedEvent.Result.ApplicationId);
    }

    private sealed class VoiceCommandEffectFixture
    {
        public Mock<IVoiceCommandDialog> Dialog { get; } = new(MockBehavior.Strict);
        public Mock<IEventDispatcher<SpeechAssistantEvent>> Dispatcher { get; }
        public SpeechAssistantEvent? DispatchedEvent { get; private set; }

        public VoiceCommandEffectFixture()
        {
            Dispatcher = SelectionDialogEffectTestFixture.CreateDispatcher(@event => DispatchedEvent = @event);
        }

        public ISetup<IVoiceCommandDialog, Task<VoiceCommandDialogResult>> ExpectDialogExecution(
            string isoCode,
            string applicationId)
            => Dialog.Setup(dialog => dialog.ExecuteAsync(
                isoCode,
                applicationId,
                null,
                It.IsAny<SpeechAssistantApplicationSessionState>(),
                It.IsAny<IReadOnlyDictionary<string, string>>(),
                It.IsAny<CancellationToken>()));

        public ValueTask ExecuteAsync(
            string? selectedIsoCode,
            string? selectedApplicationId,
            Mock<IClientMessageBus>? messageBus = null)
            => new RunVoiceCommandDialogEffect(selectedIsoCode, selectedApplicationId, SpeechAssistantApplicationSessionState.Empty)
                .ExecuteAsync(CreateContext(messageBus?.Object), Dispatcher.Object, CancellationToken.None);

        private SpeechAssistantContext CreateContext(IClientMessageBus? messageBus)
            => SpeechAssistantContextTestFactory.Create(
                messageBus is null
                    ? new NoOpClientMessageBus().Signals
                    : SpeechInteractionSignalsTestFactory.Create(messageBus),
                SpeechAssistantContextTestFactory.CreateSetup(
                    new UserLanguageState(),
                    Mock.Of<IUserLanguageSettingsWorkflow>()),
                new(
                    Mock.Of<ISpeechInputClient>(),
                    null,
                    Mock.Of<ISpeechInputClient>()),
                new(Mock.Of<ITextToSpeechPlayer>(), Mock.Of<IEarconPlayer>()),
                SpeechAssistantContextTestFactory.CreateWakeDetection(Mock.Of<IWakeWordProvider>()),
                SpeechAssistantContextTestFactory.CreateDialogs(
                    new NoOpFormsCatalogDialog(),
                    new NoOpFormSelectionDialog(),
                    Dialog.Object),
                new(NullLogger<SpeechAssistantService>.Instance));
    }
}
