using Microsoft.Extensions.DependencyInjection;

namespace Sprechen.VoiceAssistant.VoiceInteraction.Extensions;

internal static class FormVoiceCommandFieldCompletionRegistration
{
    internal static void AddServices(IServiceCollection services)
    {
        services.AddScoped<FormVoiceCommandConfirmationDecisionService>();
        services.AddScoped<FormVoiceCommandConfirmationValuePresenter>();
        services.AddScoped<FormVoiceCommandConfirmationRepairActionFlow>();
        services.AddScoped<FormClosingReviewTurnFlow>();
        services.AddScoped<FormVoiceCommandConfirmedFieldCompletionFlow>();
        services.AddScoped<FormVoiceCommandConfirmationTranscriptCapture>();
        services.AddScoped<FormVoiceCommandConfirmationMissingDecisionPolicy>();
        services.AddScoped<FormVoiceCommandConfirmationCommandDecisionMapper>();
        services.AddScoped<FormVoiceCommandConfirmationTranscriptInterpreter>();
        services.AddScoped<FormVoiceCommandConfirmationHandler>();
        services.AddScoped<FormVoiceCommandAdditionalFieldProposalHandler>();
        services.AddScoped<SpellingConfidenceEscalationPolicy>();

        services.AddScoped<CaptureReplayPolicy>();
        FormVoiceCommandFieldApplyRegistration.AddScopedServices(services);
    }
}

internal static class FormVoiceCommandFieldApplyRegistration
{
    internal static void AddScopedServices(IServiceCollection services)
    {
        services.AddScoped<FormVoiceCommandSpellingEscalationFlow>();
        services.AddScoped<FormVoiceCommandFieldApplyFailureFlow>();
        services.AddScoped<FormVoiceCommandFieldApplyService>();
    }
}
