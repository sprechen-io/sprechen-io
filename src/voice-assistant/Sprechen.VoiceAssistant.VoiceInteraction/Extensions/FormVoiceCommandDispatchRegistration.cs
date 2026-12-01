using Microsoft.Extensions.DependencyInjection;

namespace Sprechen.VoiceAssistant.VoiceInteraction.Extensions;

internal static class FormVoiceCommandDispatchRegistration
{
    internal static void AddServices(IServiceCollection services)
    {
        services.AddScoped<IFormVoiceCommandFieldInteractionHandler, FormVoiceCommandFieldInteractionHandler>();
        services.AddScoped<IFormVoiceCommandGlobalCommandHandler, FormVoiceCommandErrorHandler>();
        services.AddScoped<IFormVoiceCommandGlobalCommandHandler, FormVoiceCommandNextOpenRequiredFieldHandler>();
        services.AddScoped<IFormVoiceCommandGlobalCommandHandler, FormVoiceCommandCommandListHandler>();
        services.AddScoped<IFormVoiceCommandGlobalCommandHandler, FormVoiceCommandCancelHandler>();
        services.AddScoped<IFormVoiceCommandGlobalCommandHandler, FormVoiceCommandChangeLanguageHandler>();
        services.AddScoped<IFormVoiceCommandGlobalCommandHandler, FormVoiceCommandChangePolitenessHandler>();
        services.AddScoped<IFormVoiceCommandGlobalCommandHandler, FormVoiceCommandAllowBargeInHandler>();
        services.AddScoped<IFormVoiceCommandGlobalCommandHandler, FormVoiceCommandSwitchFormHandler>();
        services.AddScoped<IVoiceCommandDialog, FormVoiceCommandDialog>();
        services.AddScoped<IFormSilentInputTransaction, FormVoiceCommandSilentInputTransaction>();
    }
}
