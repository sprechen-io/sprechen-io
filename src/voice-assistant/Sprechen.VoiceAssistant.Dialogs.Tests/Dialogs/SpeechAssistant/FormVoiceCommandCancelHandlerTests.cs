using System.Linq.Expressions;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandCancelTestContext;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandCancelHandlerTests
{
    private static readonly Expression<Func<IFormVoiceCommandSpeechService, Task<bool?>>> ConfirmInGerman =
        service => service.ConfirmYesNoAsync(
            It.IsAny<FormVoiceCommandCaptureSettings>(),
            It.IsAny<string>(),
            "de",
            It.IsAny<SpeechCaptureTelemetryContext?>(),
            It.IsAny<CancellationToken>());

    private static readonly Expression<Func<IFormVoiceCommandSpeechService, Task>> SpeakRefractoryPromptInGerman =
        service => service.SpeakSafeAsync(
            FormConfirmationPromptBuilder.GetCancelRefractoryPrompt("de"),
            "de",
            It.IsAny<VoiceDialogSettings>(),
            It.IsAny<CancellationToken>());

    [Fact]
    public async Task HandleAsync_WhenCancelRequestedTwiceWithinRefractory_SpeaksRefractoryPrompt()
    {
        var scenario = CreateRefractoryScenario();
        var handler = scenario.CreateHandler();
        var context = CreateContext(sessionId: "session-1", out var transitions);

        var firstResult = await handler.HandleAsync(context, CancellationToken.None);
        var secondResult = await handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(firstResult);
        Assert.Null(secondResult);
        Assert.Equal([DialogStates.CancelConfirmation, DialogStates.ErrorPrompt], transitions);
        scenario.SpeechService.Verify(ConfirmInGerman, Times.Once);
        scenario.SpeechService.Verify(SpeakRefractoryPromptInGerman, Times.Once);
        scenario.Telemetry.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenRefractoryElapsed_AllowsCancelConfirmationAgain()
    {
        var scenario = new CancelScenario();
        scenario.SpeechService
            .SetupSequence(ConfirmInGerman)
            .ReturnsAsync(false)
            .ReturnsAsync(true);

        scenario.ExpectResolution(confirmed: false, refractoryBlocked: false);
        scenario.ExpectResolution(confirmed: true, refractoryBlocked: false);

        var handler = scenario.CreateHandler();
        var context = CreateContext(sessionId: "session-1", out _);

        var firstResult = await handler.HandleAsync(context, CancellationToken.None);
        scenario.Clock.UtcNow = scenario.Clock.UtcNow.AddSeconds(3);
        var secondResult = await handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(firstResult);
        Assert.NotNull(secondResult);
        Assert.True(secondResult.WasCancelled);
        scenario.SpeechService.Verify(ConfirmInGerman, Times.Exactly(2));
        scenario.SpeechService.Verify(service => service.SpeakSafeAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<VoiceDialogSettings>(),
            It.IsAny<CancellationToken>()), Times.Never);
        scenario.Telemetry.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenConfiguredRefractoryNotElapsed_BlocksCancelConfirmationAgain()
    {
        var scenario = CreateRefractoryScenario();
        var handler = scenario.CreateHandler();
        var context = CreateContext(
            sessionId: "session-1",
            out _,
            new VoiceDialogSettings { CancelRefractoryMs = 5000 });

        var firstResult = await handler.HandleAsync(context, CancellationToken.None);
        scenario.Clock.UtcNow = scenario.Clock.UtcNow.AddSeconds(3);
        var secondResult = await handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(firstResult);
        Assert.Null(secondResult);
        scenario.SpeechService.Verify(ConfirmInGerman, Times.Once);
        scenario.SpeechService.Verify(SpeakRefractoryPromptInGerman, Times.Once);
        scenario.Telemetry.VerifyAll();
    }

    private static CancelScenario CreateRefractoryScenario()
    {
        var scenario = new CancelScenario();
        scenario.SpeechService
            .Setup(ConfirmInGerman)
            .ReturnsAsync(false);
        scenario.SpeechService
            .Setup(SpeakRefractoryPromptInGerman)
            .Returns(Task.CompletedTask);

        scenario.ExpectResolution(confirmed: false, refractoryBlocked: false);
        scenario.ExpectResolution(confirmed: false, refractoryBlocked: true);
        return scenario;
    }

    private sealed class CancelScenario
    {
        internal MutableClock Clock { get; } = new(new DateTimeOffset(2026, 2, 8, 15, 0, 0, TimeSpan.Zero));
        internal Mock<IEvaluationTelemetry> Telemetry { get; } = new(MockBehavior.Strict);
        internal Mock<IFormVoiceCommandSpeechService> SpeechService { get; } = new(MockBehavior.Strict);

        internal void ExpectResolution(bool confirmed, bool refractoryBlocked)
            => Telemetry.Setup(t => t.TrackDestructiveCommandResolved(
                It.IsAny<EvaluationSession>(),
                GlobalCommandIds.Cancel,
                confirmed,
                refractoryBlocked));

        internal FormVoiceCommandCancelHandler CreateHandler()
            => new(Clock, Telemetry.Object, SpeechService.Object);
    }
}
