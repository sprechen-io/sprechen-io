using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.ModelRuntime.PromptTemplates;

/// <summary>Löst Ansagen zu Fortschritt, Annahme und Abschluss eines Formulars auf.</summary>
public static class FormProgressPromptText
{
    public static string GetAutoAdvanceManualContinuationPrompt(string isoCode, PolitenessLevel politenessLevel = PolitenessLevel.Formal)
        => DialogFlowPromptTemplates.ResolvePolitenessVariantPrompt(
            isoCode,
            FormDialogPromptIds.AutoAdvanceManualContinuation,
            politenessLevel,
            new Dictionary<string, string?>());

    public static string GetAutoAdvanceManualContinuationShortPrompt(string isoCode)
        => DialogFlowPromptTemplates.ResolvePrompt(
            isoCode,
            FormDialogPromptIds.AutoAdvanceManualContinuationShort,
            new Dictionary<string, string?>());

    public static string GetCommitAcceptedPrompt(string isoCode)
        => DialogFlowPromptTemplates.ResolvePrompt(
            isoCode,
            FormDialogPromptIds.CommitAccepted,
            new Dictionary<string, string?>());

    public static string GetProgressAnswerableTotalChangedPrompt(string isoCode, int previous, int total)
        => DialogFlowPromptTemplates.ResolvePrompt(
            isoCode,
            FormDialogPromptIds.ProgressAnswerableTotalChanged,
            new Dictionary<string, string?>
            {
                [FormPromptTemplateParameterNames.Previous] = previous.ToString(System.Globalization.CultureInfo.InvariantCulture),
                [FormPromptTemplateParameterNames.Total] = total.ToString(System.Globalization.CultureInfo.InvariantCulture)
            });

    public static string GetFormSubmittedPrompt(string isoCode)
        => DialogFlowPromptTemplates.ResolvePrompt(
            isoCode,
            FormDialogPromptIds.FormSubmitted,
            new Dictionary<string, string?>());

    public static string GetFormClosingReviewPrompt(string isoCode, PolitenessLevel politenessLevel = PolitenessLevel.Formal)
        => DialogFlowPromptTemplates.ResolvePolitenessVariantPrompt(
            isoCode,
            FormDialogPromptIds.FormClosingReview,
            politenessLevel,
            new Dictionary<string, string?>());
}
