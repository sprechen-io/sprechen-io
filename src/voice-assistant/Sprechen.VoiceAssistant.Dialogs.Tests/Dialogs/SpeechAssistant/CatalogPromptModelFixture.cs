using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class CatalogPromptModelFixture
{
    internal static CatalogPromptContext CreateConfirmationPromptContext(SelectionCommonIntentPromptIds ids)
        => CreatePromptContext(
            NamedPrompt(ids.Confirmation),
            NamedPrompt(ids.LowConfidenceConfirm),
            NumberedPrompt(ids.ExplicitAuthorization),
            NumberedPrompt(ids.VerificationUnavailable),
            NumberedPrompt(ids.InitialConfirmationHelp),
            NumberedPrompt(ids.ExplicitAuthorizationHelp),
            NumberedPrompt(ids.ConfidenceFaultRetryHelp),
            NamedPrompt(ids.NotOpenedReselect),
            NamedPrompt(ids.VerificationFailedTerminal),
            NamedPrompt(ids.RepairExhaustedTerminal),
            PlainPrompt(ids.Cancelled),
            PlainPrompt(ids.ConfirmationRepeat),
            CreatePrompt(ids.ListIntro, "id=" + ids.ListIntro + " count={{count}}"),
            CreatePrompt(ids.ListItem, "id=" + ids.ListItem + " number={{number}} name={{name}}"));

    internal static CatalogPromptContext CreatePromptContext(params CatalogVoicePrompt[] prompts)
    {
        var catalog = new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            SelectionDialog = new ApplicationSelectionDialog
            {
                SchemaVersion = "1",
                ModelVersion = "1",
                SelectionDialogId = "default.selectionDialog",
                SupportedLanguages = ["de", "en", "fr", "es", "it"],
                DefaultLanguage = "de",
                StrictLocalization = true,
                Prompts = [.. prompts]
            },
            Applications =
            [
                new ApplicationDescriptor
                {
                    ApplicationId = "sample.app",
                    DisplayName = new LocalizedText { ["en"] = "Sample" },
                    Description = new LocalizedText { ["en"] = "Sample app" },
                    SupportedLanguages = ["de", "en", "fr", "es", "it"],
                    DefaultLanguage = "de",
                    Forms =
                    [
                        new FormDescriptor
                        {
                            FormId = FormId.From("form-1"),
                            DisplayName = new LocalizedText { ["en"] = "Form 1" },
                            Description = new LocalizedText { ["en"] = "Description" },
                            LatestContractVersion = "1",
                            AvailableContractVersions = ["1"]
                        }
                    ]
                }
            ]
        };

        return CatalogPromptContext.CreateForCatalog(catalog);
    }

    internal static CatalogVoicePrompt PlainPrompt(string promptId)
        => CreatePrompt(promptId, "id=" + promptId);

    internal static CatalogVoicePrompt NamedPrompt(string promptId)
        => CreatePrompt(promptId, "id=" + promptId + " name={{name}}");

    internal static CatalogVoicePrompt NumberedPrompt(string promptId)
        => CreatePrompt(promptId, "id=" + promptId + " name={{name}} number={{number}}");

    internal static CatalogVoicePrompt CreatePrompt(string promptId, string englishText)
        => CreatePrompt(promptId, ("en", englishText));

    internal static CatalogVoicePrompt CreatePrompt(string promptId, params (string LanguageCode, string Text)[] texts)
    {
        var localizedText = new LocalizedText();
        foreach (var (languageCode, text) in texts)
        {
            localizedText[languageCode] = text;
        }

        return new CatalogVoicePrompt
        {
            PromptId = promptId,
            Text = localizedText
        };
    }
}
