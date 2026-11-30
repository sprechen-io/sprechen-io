using Microsoft.Extensions.DependencyInjection;

namespace Sprechen.VoiceAssistant.VoiceInteraction.Extensions;

internal static class FormVoiceCommandSessionServiceCollectionExtensions
{
    internal static void AddFormVoiceCommandSessionServices(this IServiceCollection services)
    {
        services.AddScoped<FormVoiceCommandSessionResultFactory>();
        services.AddScoped<FormVoiceCommandSessionSurfacePublisher>();
        services.AddSingleton<FormVoiceCommandTerminalWorkLifetime>();
        services.AddScoped<FormVoiceCommandTerminalFeedbackOwner>();
        services.AddScoped<FormVoiceCommandSessionLifecycle>();
        services.AddScoped<FormVoiceCommandFieldCoordinator>();
    }
}
