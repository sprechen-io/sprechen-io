using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.SelectionDialogRuntime.Dialogs.SpeechAssistant;

/// <summary>
/// Erkennt Präfixwerte und numerische Auswahlen im Katalog.
/// </summary>
internal interface IFormsCatalogValueMatcher
{
    string? TryExtractChangeLanguageTarget(
        FormsCatalog catalog,
        string normalized,
        string isoCode,
        PolitenessLevel politenessLevel);

    string? TryExtractSearchQuery(FormsCatalog catalog, string normalized, string isoCode, PolitenessLevel politenessLevel);

    string? TryExtractDescribeTarget(FormsCatalog catalog, string normalized, string isoCode, PolitenessLevel politenessLevel);

    string? TryExtractOpenCandidateTarget(FormsCatalog catalog, string normalized, string isoCode, PolitenessLevel politenessLevel);

    int? TryExtractNumber(FormsCatalog catalog, string normalized, string isoCode, PolitenessLevel politenessLevel);
}
