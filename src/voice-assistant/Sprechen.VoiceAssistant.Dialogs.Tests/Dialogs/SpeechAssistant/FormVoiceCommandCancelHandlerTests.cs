using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandCancelTestContext;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandCancelHandlerTests
{
    [Fact]
    public async Task HandleAsync_WhenCancelRequestedTwiceWithinRefractory_SpeaksRefractoryPrompt()
    {
        var (_, telemetry, speechService, handler) = CreateRefractoryScenario();
        var context = CreateContext(sessionId: "session-1", out var transitions);

        var firstResult = await handler.HandleAsync(context, CancellationToken.None);
        var secondResult = await handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(firstResult);
        Assert.Null(secondResult);
        Assert.Equal([DialogStates.CancelConfirmation, DialogStates.ErrorPrompt], transitions);
        speechService.Verify(service => service.ConfirmYesNoAsync(
            It.IsAny<FormVoiceCommandCaptureSettings>(),
            It.IsAny<string>(),
            "de",
            It.IsAny<SpeechCaptureTelemetryContext?>(),
            It.IsAny<CancellationToken>()), Times.Once);
        speechService.Verify(service => service.SpeakSafeAsync(
            FormConfirmationPromptBuilder.GetCancelRefractoryPrompt("de"),
            "de",
            It.IsAny<VoiceDialogSettings>(),
            It.IsAny<CancellationToken>()), Times.Once);
        telemetry.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenRefractoryElapsed_AllowsCancelConfirmationAgain()
    {
        var clock = new MutableClock(new DateTimeOffset(2026, 2, 8, 15, 0, 0, TimeSpan.Zero));
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .SetupSequence(service => service.ConfirmYesNoAsync(
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<string>(),
                "de",
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false)
            .ReturnsAsync(true);

        telemetry
            .Setup(t => t.TrackDestructiveCommandResolved(
                It.IsAny<EvaluationSession>(),
                GlobalCommandIds.Cancel,
                confirmed: false,
                refractoryBlocked: false));
        telemetry
            .Setup(t => t.TrackDestructiveCommandResolved(
                It.IsAny<EvaluationSession>(),
                GlobalCommandIds.Cancel,
                confirmed: true,
                refractoryBlocked: false));

        var handler = new FormVoiceCommandCancelHandler(clock, telemetry.Object, speechService.Object);
        var context = CreateContext(sessionId: "session-1", out _);

        var firstResult = await handler.HandleAsync(context, CancellationToken.None);
        clock.UtcNow = clock.UtcNow.AddSeconds(3);
        var secondResult = await handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(firstResult);
        Assert.NotNull(secondResult);
        Assert.True(secondResult.WasCancelled);
        speechService.Verify(service => service.ConfirmYesNoAsync(
            It.IsAny<FormVoiceCommandCaptureSettings>(),
            It.IsAny<string>(),
            "de",
            It.IsAny<SpeechCaptureTelemetryContext?>(),
            It.IsAny<CancellationToken>()), Times.Exactly(2));
        speechService.Verify(service => service.SpeakSafeAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<VoiceDialogSettings>(),
            It.IsAny<CancellationToken>()), Times.Never);
        telemetry.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenConfiguredRefractoryNotElapsed_BlocksCancelConfirmationAgain()
    {
        var (clock, telemetry, speechService, handler) = CreateRefractoryScenario();
        var context = CreateContext(
            sessionId: "session-1",
            out _,
            new VoiceDialogSettings { CancelRefractoryMs = 5000 });

        var firstResult = await handler.HandleAsync(context, CancellationToken.None);
        clock.UtcNow = clock.UtcNow.AddSeconds(3);
        var secondResult = await handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(firstResult);
        Assert.Null(secondResult);
        speechService.Verify(service => service.ConfirmYesNoAsync(
            It.IsAny<FormVoiceCommandCaptureSettings>(),
            It.IsAny<string>(),
            "de",
            It.IsAny<SpeechCaptureTelemetryContext?>(),
            It.IsAny<CancellationToken>()), Times.Once);
        speechService.Verify(service => service.SpeakSafeAsync(
            FormConfirmationPromptBuilder.GetCancelRefractoryPrompt("de"),
            "de",
            It.IsAny<VoiceDialogSettings>(),
            It.IsAny<CancellationToken>()), Times.Once);
        telemetry.VerifyAll();
    }

    private static (
        MutableClock Clock,
        Mock<IEvaluationTelemetry> Telemetry,
        Mock<IFormVoiceCommandSpeechService> SpeechService,
        FormVoiceCommandCancelHandler Handler) CreateRefractoryScenario()
    {
        var clock = new MutableClock(new DateTimeOffset(2026, 2, 8, 15, 0, 0, TimeSpan.Zero));
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(service => service.ConfirmYesNoAsync(
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<string>(),
                "de",
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        speechService
            .Setup(service => service.SpeakSafeAsync(
                FormConfirmationPromptBuilder.GetCancelRefractoryPrompt("de"),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        telemetry
            .Setup(t => t.TrackDestructiveCommandResolved(
                It.IsAny<EvaluationSession>(),
                GlobalCommandIds.Cancel,
                confirmed: false,
                refractoryBlocked: false));
        telemetry
            .Setup(t => t.TrackDestructiveCommandResolved(
                It.IsAny<EvaluationSession>(),
                GlobalCommandIds.Cancel,
                confirmed: false,
                refractoryBlocked: true));

        var handler = new FormVoiceCommandCancelHandler(clock, telemetry.Object, speechService.Object);
        return (clock, telemetry, speechService, handler);
    }
}
