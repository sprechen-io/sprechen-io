using Microsoft.Extensions.Logging;
using Moq;
using Sprechen.Voice.App.Services;
using Sprechen.Voice.App.Tests.TestDoubles;
using VoiceAssistantComponent = Sprechen.Web.SpeechComponents.Components.VoiceAssistant;

namespace Sprechen.Voice.App.Tests.Components;

[Collection(nameof(VoiceAssistantTests))]
public sealed class VoiceAssistantDisposalTests : VoiceAssistantTestContext
{
    [Fact]
    public async Task DisposeAsync_WhenInvoked_StopsSpeechAssistant()
    {
        var speechAssistantSessionController = new Mock<ISpeechAssistantSessionController>();
        speechAssistantSessionController.Setup(service => service.StopAsync(CancellationToken.None))
            .Returns(ValueTask.CompletedTask);

        var speechCaptureSurfaceController = new Mock<ISpeechCaptureSurfacePressController>();
        var logger = new RecordingLogger<VoiceAssistantComponent>();
        var messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        _ = Services.AddSpeechInteractionSignals(messageBus);

        Services.AddSingleton(speechAssistantSessionController.Object);
        Services.AddSingleton(speechCaptureSurfaceController.Object);
        Services.AddSingleton<ILogger<VoiceAssistantComponent>>(logger);
        Services.AddSingleton<IOperationalProbeSession>(new Sprechen.VoiceAssistant.EvaluationTelemetry.OperationalProbeSession());
        Services.AddSingleton(Moq.Mock.Of<IOperationalProbeBootstrapClient>());
        Services.AddSingleton<IStudyTelemetryContext>(new StudyTelemetryContext());

        var cut = Render<VoiceAssistantComponent>();

        await cut.Instance.DisposeAsync();

        speechAssistantSessionController.Verify(service => service.StopAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task DisposeAsync_WhenSpeechAssistantThrows_LogsDebug()
    {
        var speechAssistantSessionController = new Mock<ISpeechAssistantSessionController>();
        speechAssistantSessionController.Setup(service => service.StopAsync(CancellationToken.None))
            .Returns(() => new ValueTask(Task.FromException(new InvalidOperationException("boom"))));

        var speechCaptureSurfaceController = new Mock<ISpeechCaptureSurfacePressController>();
        var logger = new RecordingLogger<VoiceAssistantComponent>();
        var messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        _ = Services.AddSpeechInteractionSignals(messageBus);

        Services.AddSingleton(speechAssistantSessionController.Object);
        Services.AddSingleton(speechCaptureSurfaceController.Object);
        Services.AddSingleton<ILogger<VoiceAssistantComponent>>(logger);
        Services.AddSingleton<IOperationalProbeSession>(new Sprechen.VoiceAssistant.EvaluationTelemetry.OperationalProbeSession());
        Services.AddSingleton(Moq.Mock.Of<IOperationalProbeBootstrapClient>());
        Services.AddSingleton<IStudyTelemetryContext>(new StudyTelemetryContext());

        var cut = Render<VoiceAssistantComponent>();

        await cut.Instance.DisposeAsync();

        Assert.Contains(
            logger.Entries,
            entry => entry.Level == LogLevel.Debug &&
                     entry.Message.Contains("Stopping the speech assistant failed.", StringComparison.Ordinal));
    }
}
