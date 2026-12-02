namespace Sprechen.Speech.ModelRuntime.PromptTemplates;

/// <summary>Löst Rückmeldungen zur Übermittlung und zu Auswertungszuständen auf.</summary>
public static class EvaluationDeliveryPromptText
{
    public static string GetEvaluationDeliveryWaitingPrompt(string isoCode)
        => DialogFlowPromptTemplates.ResolvePrompt(isoCode, FormDialogPromptIds.EvaluationDeliveryWaiting, new Dictionary<string, string?>());

    public static string GetEvaluationOtherTabPrompt(string isoCode)
        => DialogFlowPromptTemplates.ResolvePrompt(isoCode, FormDialogPromptIds.EvaluationOtherTab, new Dictionary<string, string?>());

    public static string GetEvaluationPermanentFailurePrompt(string isoCode)
        => DialogFlowPromptTemplates.ResolvePrompt(isoCode, FormDialogPromptIds.EvaluationPermanentFailure, new Dictionary<string, string?>());

    public static string GetEvaluationLocalCommitWaitingPrompt(string isoCode)
        => DialogFlowPromptTemplates.ResolvePrompt(isoCode, FormDialogPromptIds.EvaluationLocalCommitWaiting, new Dictionary<string, string?>());

    public static string GetEvaluationTaskCancelledPrompt(string isoCode)
        => DialogFlowPromptTemplates.ResolvePrompt(isoCode, FormDialogPromptIds.EvaluationTaskCancelled, new Dictionary<string, string?>());

    public static string GetEvaluationTechnicalFailurePrompt(string isoCode)
        => DialogFlowPromptTemplates.ResolvePrompt(isoCode, FormDialogPromptIds.EvaluationTechnicalFailure, new Dictionary<string, string?>());

    public static string GetEvaluationRestoredAbandonedPrompt(string isoCode)
        => DialogFlowPromptTemplates.ResolvePrompt(isoCode, FormDialogPromptIds.EvaluationRestoredAbandoned, new Dictionary<string, string?>());
}
