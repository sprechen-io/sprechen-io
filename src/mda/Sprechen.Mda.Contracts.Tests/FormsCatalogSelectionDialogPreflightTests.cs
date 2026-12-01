using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Preflight;
using Xunit;
using static Sprechen.Mda.Contracts.Tests.FormsCatalogPreflightAssertions;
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
        catalog.SelectionDialog = CreateSparseSelectionDialog("de", "en");
        catalog.SelectionDialog.Intents.Add(
            CreateIntent(CatalogVoiceIntentId.Help, CatalogVoiceIntentMatchMode.Phrase, "hilfe"));

        var result = FormsCatalogPreflight.Validate(catalog);

        AssertInvalidPreflight(result, PreflightCodes.ErrorLocalizationMissing, "$.selectionDialog.intents[0].utterances[0]");
    }

    [Fact]
    public void Validate_WhenSelectionDialogNumberWordValueIsDuplicated_ReturnsError()
    {
        var catalog = CreateValidCatalog();
        catalog.SelectionDialog = CreateSparseSelectionDialog("de");
        catalog.SelectionDialog.NumberWords.Add(CreateNumberWord(1, "eins"));
        catalog.SelectionDialog.NumberWords.Add(CreateNumberWord(1, "erste"));

        var result = FormsCatalogPreflight.Validate(catalog);

        AssertInvalidPreflight(result, PreflightCodes.ErrorIdDuplicate, "$.selectionDialog.numberWords[1].value");
    }

    private static ApplicationSelectionDialog CreateSparseSelectionDialog(params string[] supportedLanguages) => new()
    {
        SelectionDialogId = "default.selectionDialog",
        ModelVersion = "1",
        SupportedLanguages = [..supportedLanguages],
        StrictLocalization = true,
        DefaultLanguage = "de"
    };
}
