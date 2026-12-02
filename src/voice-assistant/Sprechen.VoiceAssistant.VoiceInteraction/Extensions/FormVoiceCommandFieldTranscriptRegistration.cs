using Microsoft.Extensions.DependencyInjection;

namespace Sprechen.VoiceAssistant.VoiceInteraction.Extensions;

internal static class FormVoiceCommandFieldTranscriptRegistration
{
    internal static void AddServices(IServiceCollection services)
    {
        services.AddScoped<FormVoiceCommandFieldErrorHandlingService>();
        FormVoiceCommandAccumulationWorkflowRegistration.AddScopedServices(services);
        services.AddScoped<DateComponentEntryWorkflowDriver>();
        services.AddScoped<FormVoiceCommandAmbiguitySignalEligibility>();
        services.AddScoped<FormVoiceCommandAmbiguityLabelResolver>();
        services.AddScoped<FormVoiceCommandAmbiguousSignalDetector>();
        services.AddScoped<FormVoiceCommandAmbiguityResolver>();
        services.AddScoped<FormVoiceCommandFieldTranscriptCapture>();
        services.AddScoped<InputVsCommandResolutionStrategyMapper>();
        services.AddScoped<FormVoiceCommandInputVsCommandTelemetry>();
        services.AddScoped<FormVoiceCommandParsedCommandFailureDecisionResolver>();
        services.AddScoped<FormVoiceCommandParsedCommandExecutionDecisionResolver>();
        services.AddScoped<ParsedCommandBranchDecisionResolver>();
        services.AddScoped<ParsedCommandBranch>();
        services.AddScoped<FormVoiceCommandInputAvailabilityGuard>();
        services.AddScoped<FormVoiceCommandDateComponentTranscriptBranch>();
        services.AddScoped<FormVoiceCommandDigitsTranscriptBranch>();
        services.AddScoped<FormVoiceCommandSpellingTranscriptBranch>();
        services.AddScoped<FormVoiceCommandSetTranscriptBranch>();
        services.AddScoped<FormVoiceCommandAmbiguityTranscriptBranch>();
        services.AddScoped<FormVoiceCommandTranscriptSourceResolver>();
        services.AddScoped<FormVoiceCommandParsedCommandResolver>();
        services.AddScoped<FormVoiceCommandInterpretationModeResolver>();
        services.AddScoped<FormVoiceCommandTranscriptInterpretationService>();
        services.AddScoped<FormVoiceCommandFieldValueTranscriptRouter>();
        services.AddScoped<FormVoiceCommandFieldTranscriptOrchestrator>();
        services.AddScoped<FormVoiceCommandFieldEntryDependencies>();
        services.AddScoped<SpeakReadOnlyFieldAsync>(static provider =>
            provider.GetRequiredService<IFormVoiceCommandSpeechService>().SpeakSafeAsync);
        services.AddScoped<FormVoiceCommandReadOnlyFieldSpeaker>();
    }
}

internal static class FormVoiceCommandAccumulationWorkflowRegistration
{
    internal static void AddScopedServices(IServiceCollection services)
    {
        services.AddScoped<CharacterAccumulationWorkflowDriver>();
        services.AddScoped<CharacterAccumulationAnchoredCommandFlow>();
        services.AddScoped<WorkflowUnrecognizedInputAnnouncer>();

        services.AddScoped<DigitsWorkflowLocalCommandMapper>();
        services.AddScoped<DigitsWorkflowGlobalCommandMapper>();
        services.AddScoped<DigitsWorkflowCommandResolver>();
        services.AddScoped<DigitsWorkflowTranscriptCapture>();
        services.AddScoped<DigitsWorkflowNoValuePrompt>();
        services.AddScoped<DigitsWorkflowCommandActionFlow>();
        services.AddScoped<DigitsWorkflowInputRejectionFlow>();
        services.AddScoped<DigitsAccumulationStrategyFactory>();
        services.AddScoped<FormVoiceCommandDigitsWorkflowService>();

        services.AddScoped<SpellingWorkflowLocalCommandMapper>();
        services.AddScoped<SpellingWorkflowGlobalCommandMapper>();
        services.AddScoped<SpellingWorkflowCommandResolver>();
        services.AddScoped<SpellingWorkflowNoValuePrompt>();
        services.AddScoped<SpellingWorkflowCommandActionFlow>();
        services.AddScoped<SpellingWorkflowInputRejectionFlow>();
        services.AddScoped<SpellingAccumulationStrategyFactory>();
        services.AddScoped<FormVoiceCommandSpellingWorkflowService>();

        services.AddScoped<SetWorkflowGlobalCommandMapper>();
        services.AddScoped<SetWorkflowCommandResolver>();
        services.AddScoped<SetWorkflowCommandActionFlow>();
        services.AddScoped<SetWorkflowInputRejectionFlow>();
        services.AddScoped<SetAccumulationStrategyFactory>();
        services.AddScoped<FormVoiceCommandSetWorkflowService>();
    }
}
