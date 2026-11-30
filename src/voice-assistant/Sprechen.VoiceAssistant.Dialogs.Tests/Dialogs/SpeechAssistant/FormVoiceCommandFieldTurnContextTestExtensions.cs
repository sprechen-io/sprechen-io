using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldTurnContextTestExtensions
{
    internal static FormVoiceCommandFieldTurnContext CreateApplyTurnContext(
        FormVoiceCommandContext context,
        IFormDialogRuntime interpreter,
        FormFieldSnapshot field,
        EvaluationSession session,
        FormVoiceCommandStateTracker stateTracker)
        => CreateTurnContext(
            context, interpreter, field, session, stateTracker,
            FormVoiceCommandFieldApplyFixture.CreateAutoHelpTracker(interpreter));

    internal static Task<FormVoiceCommandFieldHandlingResult> ApplyCapturedTranscriptAsync(
        this FormVoiceCommandFieldApplyService service,
        FormVoiceCommandFieldTurnContext turnContext,
        InputMode expectedInputMode,
        string transcriptForApply,
        int? sttConfidencePercent,
        CancellationToken cancellationToken)
        => service.ApplyAsync(
            turnContext,
            new FormVoiceCommandFieldApplyRequest(
                expectedInputMode, transcriptForApply, ambiguityTelemetry: null, sttConfidencePercent),
            cancellationToken);

    public static Task<FormVoiceCommandFieldHandlingResult> HandleManualCorrectionRequestedAsync(
        this FormVoiceCommandFieldErrorHandlingService service,
        FormVoiceCommandContext context,
        EvaluationSession session,
        FormFieldSnapshot field,
        FormVoiceCommandStateTracker stateTracker,
        CancellationToken cancellationToken)
    {
        return service.HandleManualCorrectionRequestedAsync(
            CreateTurnContext(
                context,
                Mock.Of<IFormDialogRuntime>(),
                field,
                session,
                stateTracker,
                new FormVoiceCommandAutoHelpTracker(
                    context.VoiceSettings,
                    Mock.Of<IFormVoiceCommandPromptService>(),
                    Mock.Of<IFormVoiceCommandDialogStateTracker>(),
                    Mock.Of<IFormDialogRuntime>(),
                    context.IsoCode)),
            cancellationToken);
    }

    internal static FormVoiceCommandAutoHelpTracker CreateNoRetryAutoHelpTracker(
        FormVoiceCommandStateTracker stateTracker,
        IFormDialogRuntime interpreter)
        => new(
            new VoiceDialogSettings { MaxRetries = 0 },
            Mock.Of<IFormVoiceCommandPromptService>(),
            stateTracker,
            interpreter,
            isoCode: "de");

    internal static FormVoiceCommandFieldTurnContext CreateTurnContext(
        FormVoiceCommandContext context,
        IFormDialogRuntime interpreter,
        FormFieldSnapshot field,
        EvaluationSession session,
        FormVoiceCommandStateTracker stateTracker,
        FormVoiceCommandAutoHelpTracker autoHelp,
        Func<IFormDialogPrivacyReadbackPolicy>? createPrivacyReadbackPolicy = null)
        => new(
            context,
            interpreter,
            field,
            session,
            stateTracker,
            new FormVoiceCommandFieldFeedback(autoHelp, new FormVoiceCommandUnrecognizedInputEscalationPolicy()),
            createPrivacyReadbackPolicy is null
                ? interpreter as IFormDialogPrivacyReadbackPolicy ?? Mock.Of<IFormDialogPrivacyReadbackPolicy>()
                : createPrivacyReadbackPolicy());
}
