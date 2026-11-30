using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.CatalogPromptModelFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormsCatalogListPromptFixture
{
    internal static CatalogPromptContext CreateInventoryListPromptContext()
        => CreatePromptContext(
            CreatePrompt(CatalogDialogPromptIds.AppListIntro, "intro {{count}}"),
            CreateInventoryItemPrompt("en"),
            CreateListSelectionPrompt());

    internal static CatalogPromptContext CreateSearchResultsPromptContext()
        => CreatePromptContext(
            CreatePrompt(CatalogDialogPromptIds.AppSearchResultsIntro, "found {{count}} for {{query}}"),
            CreatePrompt(CatalogDialogPromptIds.AppSearchResultsItem, "result {{number}} {{name}}"),
            CreateListSelectionPrompt());

    internal static CatalogVoicePrompt CreateInventoryItemPrompt(string isoCode)
        => CreatePrompt(CatalogDialogPromptIds.AppListItem, (isoCode, "item {{number}} {{name}}"));

    internal static CatalogVoicePrompt CreateListSelectionPrompt()
        => CreatePrompt(CatalogDialogPromptIds.AppListSelectPrompt, "select");
}
