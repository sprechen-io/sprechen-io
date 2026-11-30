using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Preflight;
using Xunit;
using static Sprechen.Mda.Contracts.Tests.FormsCatalogPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

public sealed class FormsCatalogSelectionDialogPreflightTests
{
    [Fact]
    public void Validate_WhenSelectionDialogIntentLocalizationMissing_ReturnsError()
    {
        var catalog = CreateValidCatalog();
        catalog.Applications[0].SupportedLanguages = ["de", "en"];
        catalog.Applications[0].DefaultLanguage = "de";
        catalog.Applications[0].DisplayName["en"] = "App 1";
        catalog.Applications[0].Description["en"] = "Description 1";
        catalog.Applications[0].Forms[0].DisplayName["en"] = "Form 1";
        catalog.Applications[0].Forms[0].Description["en"] = "Form Description";
        catalog.SelectionDialog = new ApplicationSelectionDialog
        {
            SelectionDialogId = "default.selectionDialog",
            ModelVersion = "1",
            SupportedLanguages = ["de", "en"],
            StrictLocalization = true,
            DefaultLanguage = "de",
            Intents =
            {
                new CatalogVoiceIntent
                {
                    IntentId = CatalogVoiceIntentId.Help,
                    MatchMode = CatalogVoiceIntentMatchMode.Phrase,
                    Utterances =
                    [
                        new LocalizedText
                        {
                            ["de"] = "hilfe"
                        }
                    ]
                }
            }
        };

        var result = FormsCatalogPreflight.Validate(catalog);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, error =>
            error.Code == PreflightCodes.ErrorLocalizationMissing
            && error.Path == "$.selectionDialog.intents[0].utterances[0]");
    }

    [Fact]
    public void Validate_WhenSelectionDialogNumberWordValueIsDuplicated_ReturnsError()
    {
        var catalog = CreateValidCatalog();
        catalog.SelectionDialog = new ApplicationSelectionDialog
        {
            SelectionDialogId = "default.selectionDialog",
            ModelVersion = "1",
            SupportedLanguages = ["de"],
            StrictLocalization = true,
            DefaultLanguage = "de",
            NumberWords =
            {
                new CatalogVoiceNumberWord
                {
                    Value = 1,
                    Utterances =
                    [
                        new LocalizedText
                        {
                            ["de"] = "eins"
                        },
                    ]
                },
                new CatalogVoiceNumberWord
                {
                    Value = 1,
                    Utterances =
                    [
                        new LocalizedText
                        {
                            ["de"] = "erste"
                        }
                    ]
                }
            }
        };

        var result = FormsCatalogPreflight.Validate(catalog);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, error =>
            error.Code == PreflightCodes.ErrorIdDuplicate
            && error.Path == "$.selectionDialog.numberWords[1].value");
    }
}
