using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Localization;

namespace Sprechen.Contracts.FormSurfaces;

/// <summary>
/// Wählt Texte für die Formularoberfläche nach der Lokalisierung des Vertrags aus.
/// </summary>
internal static class FormSurfaceLocalizedText
{
    internal static void ValidateLanguageAndPoliteness(string requestedLanguage, PolitenessLevel politenessLevel)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requestedLanguage);

        if (!Enum.IsDefined(politenessLevel))
        {
            throw new ArgumentOutOfRangeException(nameof(politenessLevel), politenessLevel, "Unknown politeness level.");
        }
    }

    internal static string? ResolveTrimmed(
        FormContract contract,
        LocalizedText text,
        string requestedLanguage,
        PolitenessLevel politenessLevel)
    {
        if (!LocalizedTextResolver.TryResolve(
                text,
                requestedLanguage,
                contract.DefaultLanguage,
                contract.SupportedLanguages,
                contract.StrictLocalization,
                politenessLevel,
                out var candidate)
            || string.IsNullOrWhiteSpace(candidate))
        {
            return null;
        }

        return candidate.Trim();
    }

    internal static string? ResolveOptionalTrimmed(
        FormContract contract,
        LocalizedText? text,
        string requestedLanguage,
        PolitenessLevel politenessLevel)
    {
        return text is null ? null : ResolveTrimmed(contract, text, requestedLanguage, politenessLevel);
    }
}
