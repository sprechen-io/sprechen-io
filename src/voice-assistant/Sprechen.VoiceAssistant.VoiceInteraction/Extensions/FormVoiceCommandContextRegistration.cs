using Microsoft.Extensions.DependencyInjection;

namespace Sprechen.VoiceAssistant.VoiceInteraction.Extensions;

internal static class FormVoiceCommandContextRegistration
{
    internal static void AddServices(IServiceCollection services)
    {
        services.AddScoped<FormVoiceCommandCatalogSnapshotLoader>();
        services.AddScoped<FormVoiceCommandContractLoader>();
        services.AddFormVoiceCommandSessionServices();
        services.AddScoped<SharedVariableTargetVariableSet>();
        services.AddScoped<SharedVariableSourceFormOrder>();
        services.AddScoped<SharedVariableContractUsageResolver>();
        services.AddScoped<SharedVariableAdoptionSourceResolver>();
        services.AddScoped<SharedVariableAdoptionFlow>();
        services.AddScoped<SharedVariableResolver>();
        services.AddScoped<SharedVariableAnnouncementLabelResolver>();
        services.AddScoped<SharedVariableAnnouncementSourceResolver>();
        services.AddScoped<SharedVariableAnnouncementContentResolver>();
        services.AddScoped<SharedVariableAnnouncementPromptResolver>();
        services.AddScoped<IFormVoiceCommandContextLoader, FormVoiceCommandContextLoader>();
        services.AddScoped<IFormVoiceCommandSessionRunner, FormVoiceCommandSessionRunner>();
        services.AddScoped<IFormVoiceCommandSharedVariableAnnouncementService, FormVoiceCommandSharedVariableAnnouncementService>();
        services.AddScoped<FormVoiceCommandFocusedFieldHelpSpeaker>();
        services.AddScoped<FormVoiceCommandPromptTextResolver>();
        services.AddScoped<FormVoiceCommandPromptIdSpeaker>();
        services.AddScoped<FormVoiceCommandFormOrientationSpeaker>();
        services.AddScoped<IFormVoiceCommandPromptService, FormVoiceCommandPromptService>();
        services.AddScoped<IFormVoiceCommandSubmissionService, FormVoiceCommandSubmissionService>();
    }
}
