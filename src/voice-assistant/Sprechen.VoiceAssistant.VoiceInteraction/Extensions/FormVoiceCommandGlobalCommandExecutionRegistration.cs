using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Sprechen.VoiceAssistant.VoiceInteraction.Extensions;

internal static class FormVoiceCommandGlobalCommandExecutionRegistration
{
    internal static void AddServices(IServiceCollection services)
    {
        services.TryAddScoped<LanguageChangeTargetResolver>();
        services.AddScoped<FormVoiceCommandPolitenessResolver>();
        services.AddSingleton<FormVoiceCommandFormDisplayNameResolver>();
        services.AddSingleton<FormVoiceCommandNumericFormArgumentMatcher>();
        services.AddSingleton<FormVoiceCommandNamedFormArgumentMatcher>();
        services.AddSingleton<IFormVoiceCommandFormMatcher, FormVoiceCommandFormMatcher>();
        services.AddScoped<FormVoiceCommandSwitchFormNavigationExit>();
        services.AddScoped<FormVoiceCommandSwitchFormTargetResolver>();
        services.AddScoped<FormVoiceCommandSwitchFormPrerequisiteResolver>();
        services.AddScoped<FormVoiceCommandSwitchFormPrerequisiteGuard>();
        services.AddScoped<FormVoiceCommandSwitchFormConfirmationFlow>();
        services.AddScoped<FormVoiceCommandGlobalCommandExecutionService>();
    }
}
