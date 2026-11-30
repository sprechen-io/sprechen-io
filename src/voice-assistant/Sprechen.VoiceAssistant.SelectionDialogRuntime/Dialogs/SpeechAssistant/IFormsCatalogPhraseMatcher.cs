using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.SelectionDialogRuntime.Dialogs.SpeechAssistant;

/// <summary>
/// Erkennt modellierte Katalogbefehle anhand ihrer Phrasen.
/// </summary>
internal interface IFormsCatalogPhraseMatcher
{
    bool IsConfirmNo(FormsCatalog catalog, string normalized, string isoCode, PolitenessLevel politenessLevel);

    bool IsConfirmYes(FormsCatalog catalog, string normalized, string isoCode, PolitenessLevel politenessLevel);

    bool IsCancel(FormsCatalog catalog, string normalized, string isoCode, PolitenessLevel politenessLevel);

    bool IsChangeLanguage(FormsCatalog catalog, string normalized, string isoCode, PolitenessLevel politenessLevel);

    bool IsRepeat(FormsCatalog catalog, string normalized, string isoCode, PolitenessLevel politenessLevel);

    bool IsHelp(FormsCatalog catalog, string normalized, string isoCode, PolitenessLevel politenessLevel);

    bool IsList(FormsCatalog catalog, string normalized, string isoCode, PolitenessLevel politenessLevel);
}
