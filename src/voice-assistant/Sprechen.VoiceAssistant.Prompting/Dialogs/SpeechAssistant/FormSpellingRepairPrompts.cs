using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>Formuliert Korrektur- und Bearbeitungshinweise für buchstabierte Eingaben.</summary>
public static class FormSpellingRepairPrompts
{
    public static string GetSpellingLowConfidenceRepairPrompt(
        FormPromptContext context,
        string fieldLabel,
        string confirmationValue,
        bool includesValue)
    {
        var contract = context.GetContract();
        const string promptId = FormDialogPromptIds.SpellingLowConfidenceRepair;
        var variant = FormDialogPromptIdVariantResolver.ResolvePolitenessVariantPromptId(promptId, context.PolitenessLevel);
        var parameters = ConfirmationPromptPrefix.CreateConfirmationPrefixParameters(
            context.IsoCode, fieldLabel, confirmationValue, includesValue);
        var fallback = FormPromptResolution.ResolveFallbackPrompt(context.IsoCode, variant, parameters);

        return FormPromptResolution.ResolveOptionalContract(contract, context, promptId, fallback, parameters);
    }

    public static string GetSpellingLastCharacterRemovedPrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel)
        => FormPromptResolution.ResolveOptionalContract(
            new FormPromptContext(contract, isoCode, politenessLevel), FormDialogPromptIds.SpellingLastCharacterRemoved);

    public static string GetSpellingLastBlockRemovedPrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel)
        => FormPromptResolution.ResolveOptionalContract(
            new FormPromptContext(contract, isoCode, politenessLevel), FormDialogPromptIds.SpellingLastBlockRemoved);

    public static string GetSpellingBufferClearedPrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel)
        => FormPromptResolution.ResolveOptionalContract(
            new FormPromptContext(contract, isoCode, politenessLevel), FormDialogPromptIds.SpellingBufferCleared);
}
