using Microsoft.Extensions.DependencyInjection;

namespace Sprechen.VoiceAssistant.VoiceInteraction.Extensions;

/// <summary>
/// Registriert die Formular-Sprachinteraktionsdienste und ihre vorgesehenen
/// Lebensdauern im DI-Container, damit der Formularlauf deren gemeinsame Verträge auflösen kann.
/// </summary>
public static class WebSprechenSpeechAssistantVoiceInteractionServiceCollectionExtensions
{
    public static IServiceCollection AddWebSprechenSpeechAssistantVoiceInteraction(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        FormVoiceCommandContextRegistration.AddServices(services);
        FormVoiceCommandGlobalCommandExecutionRegistration.AddServices(services);
        FormVoiceCommandFieldTranscriptRegistration.AddServices(services);
        FormVoiceCommandFieldCompletionRegistration.AddServices(services);
        FormVoiceCommandDispatchRegistration.AddServices(services);

        return services;
    }
}
