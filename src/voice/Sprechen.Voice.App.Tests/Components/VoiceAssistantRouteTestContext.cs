using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Moq;
using Sprechen.Speech.TestDoubles;
using Sprechen.Voice.App.Services;
using Sprechen.Voice.App.Tests.TestDoubles;
using VoiceAssistantComponent = Sprechen.Web.SpeechComponents.Components.VoiceAssistant;

namespace Sprechen.Voice.App.Tests.Components;

public abstract class VoiceAssistantRouteTestContext : VoiceAssistantTestContext
{
    protected StudyTelemetryContext RenderWithUrl(
        string url,
        Mock<ISpeechAssistantSessionController>? speechAssistantSessionController = null)
    {
        speechAssistantSessionController ??= new Mock<ISpeechAssistantSessionController>();
        var studyTelemetryContext = new StudyTelemetryContext();
        var messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        _ = Services.AddSpeechInteractionSignals(messageBus);

        RegisterRouteServices(url, speechAssistantSessionController, studyTelemetryContext);

        _ = Render<VoiceAssistantComponent>();
        return studyTelemetryContext;
    }

    protected IRenderedComponent<VoiceAssistantComponent> RenderCutWithUrl(
        string url,
        string? invalidStudyLinkHeading = null,
        string? invalidStudyLinkMessage = null)
    {
        var speechAssistantSessionController = new Mock<ISpeechAssistantSessionController>();
        var studyTelemetryContext = new StudyTelemetryContext();
        var messageBus = new ClientMessageBus(new RecordingLogger<ClientMessageBus>());
        _ = Services.AddSpeechInteractionSignals(messageBus);

        RegisterRouteServices(url, speechAssistantSessionController, studyTelemetryContext);

        return Render<VoiceAssistantComponent>(parameters =>
        {
            if (invalidStudyLinkHeading is not null)
            {
                parameters.Add(component => component.InvalidStudyLinkHeading, invalidStudyLinkHeading);
            }

            if (invalidStudyLinkMessage is not null)
            {
                parameters.Add(component => component.InvalidStudyLinkMessage, invalidStudyLinkMessage);
            }
        });
    }

    protected void RegisterRouteServices(
        string url,
        Mock<ISpeechAssistantSessionController> speechAssistantSessionController,
        StudyTelemetryContext studyTelemetryContext)
    {
        Services.AddSingleton<NavigationManager>(new FixedLocationNavigation("https://localhost/", url));
        Services.AddSingleton(speechAssistantSessionController.Object);
        Services.AddSingleton(new Mock<ISpeechCaptureSurfacePressController>().Object);
        Services.AddSingleton<ILogger<VoiceAssistantComponent>>(new RecordingLogger<VoiceAssistantComponent>());
        Services.AddSingleton<IOperationalProbeSession>(new Sprechen.VoiceAssistant.EvaluationTelemetry.OperationalProbeSession());
        Services.AddSingleton(Moq.Mock.Of<IOperationalProbeBootstrapClient>());
        Services.AddSingleton<IStudyTelemetryContext>(studyTelemetryContext);
    }
}
