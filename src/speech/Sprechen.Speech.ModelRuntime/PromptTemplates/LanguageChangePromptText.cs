using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.ModelRuntime.PromptTemplates;

/// <summary>Löst Ansagen zur Sprachwahl und zum Sprachwechsel auf.</summary>
public static class LanguageChangePromptText
{
    public static string GetMissingArgumentPrompt(
        string isoCode,
        string supportedLanguages,
        PolitenessLevel politenessLevel = PolitenessLevel.Formal,
        FormContract? contract = null)
    {
        var parameters = new Dictionary<string, string?> { [FormPromptTemplateParameterNames.Items] = supportedLanguages };
        const string promptId = FormDialogPromptIds.ChangeLanguageMissingArgument;
        // Bei einer Vertragsansage den bisherigen formellen Ersatztext vorbereiten.
        var fallback = DialogFlowPromptTemplates.ResolvePolitenessVariantPrompt(
            isoCode, promptId, contract is null ? politenessLevel : PolitenessLevel.Formal, parameters);
        return ResolveWithContract(contract, promptId, isoCode, politenessLevel, fallback, parameters);
    }

    public static string GetUnsupportedPrompt(
        string isoCode,
        string supportedLanguages,
        PolitenessLevel politenessLevel = PolitenessLevel.Formal,
        FormContract? contract = null)
        => ResolvePlainPrompt(
            isoCode, FormDialogPromptIds.ChangeLanguageUnsupported, FormPromptTemplateParameterNames.Items, supportedLanguages, politenessLevel, contract);

    public static string GetAlreadySelectedPrompt(
        string isoCode,
        string languageName,
        PolitenessLevel politenessLevel = PolitenessLevel.Formal,
        FormContract? contract = null)
        => ResolvePlainPrompt(
            isoCode, FormDialogPromptIds.ChangeLanguageAlreadySelected, FormPromptTemplateParameterNames.LanguageName, languageName, politenessLevel, contract);

    public static string GetConfirmationPrompt(
        string isoCode,
        string languageName,
        PolitenessLevel politenessLevel = PolitenessLevel.Formal,
        FormContract? contract = null)
        => ResolvePlainPrompt(
            isoCode, FormDialogPromptIds.ChangeLanguageConfirmation, FormPromptTemplateParameterNames.LanguageName, languageName, politenessLevel, contract);

    public static string GetKeptPrompt(string isoCode, string languageName)
        => DialogFlowPromptTemplates.ResolvePrompt(
            isoCode,
            FormDialogPromptIds.ChangeLanguageKept,
            new Dictionary<string, string?>
            {
                [FormPromptTemplateParameterNames.LanguageName] = languageName
            });

    private static string ResolvePlainPrompt(
        string isoCode,
        string promptId,
        string parameterName,
        string value,
        PolitenessLevel politenessLevel,
        FormContract? contract)
    {
        var parameters = new Dictionary<string, string?> { [parameterName] = value };
        var fallback = DialogFlowPromptTemplates.ResolvePrompt(isoCode, promptId, parameters);
        return ResolveWithContract(contract, promptId, isoCode, politenessLevel, fallback, parameters);
    }

    private static string ResolveWithContract(
        FormContract? contract,
        string promptId,
        string isoCode,
        PolitenessLevel politenessLevel,
        string fallback,
        IReadOnlyDictionary<string, string?> parameters)
    {
        if (contract is null)
        {
            return fallback;
        }

        if (FormContractPromptResolver.TryResolvePrompt(contract, promptId, isoCode, politenessLevel, parameters, out var overridden))
        {
            return overridden;
        }

        var normalizedIsoCode = IsoCode.TryNormalizeIso6391(isoCode) ?? VoiceInterfaceModelCatalog.DefaultLanguage;
        if (!VoiceInterfaceModelCatalog.Resources.TryGetPolitenessVariantPromptTemplate(
                promptId, normalizedIsoCode, politenessLevel, out var template))
        {
            return fallback;
        }

        var variant = PromptTemplateFormatter.Apply(template, parameters);
        return string.IsNullOrWhiteSpace(variant) ? fallback : variant;
    }
}
