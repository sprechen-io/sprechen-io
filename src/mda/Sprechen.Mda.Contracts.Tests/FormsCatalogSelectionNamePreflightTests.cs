using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Preflight;
using Xunit;
using static Sprechen.Mda.Contracts.Tests.FormsCatalogPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

public sealed class FormsCatalogSelectionNamePreflightTests
{
    [Fact]
    public void SelectionNamePreflightCodes_PreserveStableWireValues()
    {
        Assert.Equal("E_SELECTION_NAME_EMPTY", PreflightCodes.ErrorSelectionNameEmpty);
        Assert.Equal("E_SELECTION_NAME_DUPLICATE", PreflightCodes.ErrorSelectionNameDuplicate);
        Assert.Equal("E_SELECTION_NAME_INTENT_COLLISION", PreflightCodes.ErrorSelectionNameIntentCollision);
        Assert.Equal("E_SELECTION_NAME_WAKE_COLLISION", PreflightCodes.ErrorSelectionNameWakeCollision);
    }

    [Fact]
    public void Validate_WhenApplicationDisplayNameIsPunctuationOnly_ReturnsResolvedKeyErrorsForBothRegisters()
    {
        var catalog = CreateValidCatalog();
        catalog.Applications[0].DisplayName["de"] = "...!?";

        var result = FormsCatalogPreflight.Validate(catalog);

        AssertEmptySelectionNameKeys(result, "$.applications[0].displayName['de']", "app1");
    }

    [Fact]
    public void Validate_WhenFormDisplayNameIsPunctuationOnly_ReturnsResolvedKeyErrorsForBothRegisters()
    {
        var catalog = CreateValidCatalog();
        catalog.Applications[0].Forms[0].DisplayName["de"] = "---";

        var result = FormsCatalogPreflight.Validate(catalog);

        AssertEmptySelectionNameKeys(result, "$.applications[0].forms[0].displayName['de']", "form1");
    }

    [Fact]
    public void Validate_WhenApplicationNamesShareCompactKey_ReturnsDuplicateOnLaterCatalogElement()
    {
        var catalog = CreateValidCatalog();
        catalog.Applications.Add(CreateApplication("app2", "aPP-1", "Second Form"));

        var result = FormsCatalogPreflight.Validate(catalog);

        AssertDuplicateSelectionNameKeys(
            result,
            "$.applications[1].displayName['de']",
            "app2",
            "normalized key 'app1'",
            "$.applications[0].displayName['de']");
    }

    [Fact]
    public void Validate_WhenFormNamesShareCompactKey_ReturnsDuplicateOnLaterForm()
    {
        var catalog = CreateValidCatalog();
        catalog.Applications[0].Forms.Add(CreateForm("form2", "fORM-1"));

        var result = FormsCatalogPreflight.Validate(catalog);

        AssertDuplicateSelectionNameKeys(
            result,
            "$.applications[0].forms[1].displayName['de']",
            "form2",
            "normalized key 'form1'",
            "$.applications[0].forms[0].displayName['de']");
    }

    [Fact]
    public void Validate_WhenNamesOnlyOverlapPartiallyOrAcrossAllowedScopes_DoesNotReturnDuplicate()
    {
        var catalog = CreateValidCatalog();
        catalog.Applications[0].DisplayName["de"] = "Demo";
        catalog.Applications[0].DisplayName["en"] = "Demo Plus";
        catalog.Applications[0].Description["en"] = "First application";
        catalog.Applications[0].SupportedLanguages = ["de", "en"];
        catalog.Applications[0].Forms[0].DisplayName["de"] = "Shared Form";
        catalog.Applications[0].Forms[0].DisplayName["en"] = "First English Form";
        catalog.Applications[0].Forms[0].Description["en"] = "First English description";
        catalog.Applications[0].Forms.Add(CreateForm("form2", "Demo Plus"));
        catalog.Applications[0].Forms[1].DisplayName["en"] = "Second English Form";
        catalog.Applications[0].Forms[1].Description["en"] = "Second English description";
        var secondApplication = CreateApplication("app2", "Demo Plus", "Shared Form");
        secondApplication.DisplayName["en"] = "Other English Application";
        secondApplication.Description["en"] = "Second application";
        secondApplication.SupportedLanguages = ["de", "en"];
        secondApplication.Forms[0].DisplayName["en"] = "Other English Form";
        secondApplication.Forms[0].Description["en"] = "Other English description";
        catalog.Applications.Add(secondApplication);
        catalog.SelectionDialog.SupportedLanguages = ["de", "en"];
        catalog.SelectionDialog.Prompts[0].Text["en"] = "help";
        catalog.SelectionDialog.Prompts[1].Text["en"] = "Please say yes or no.";
        catalog.SelectionDialog.Prompts[2].Text["en"] = "Please say yes or no.";
        catalog.SelectionDialog.Intents[0].Utterances[0]["en"] = "help";
        catalog.SelectionDialog.NumberWords[0].Utterances[0]["en"] = "one";

        var result = FormsCatalogPreflight.Validate(catalog);

        Assert.True(result.Ok, PreflightIssueFormatter.Format(result.Errors));
        Assert.DoesNotContain(result.Errors, error => error.Code == PreflightCodes.ErrorSelectionNameDuplicate);
    }

    private static void AssertEmptySelectionNameKeys(PreflightResult result, string path, string id)
    {
        var errors = result.Errors
            .Where(error => error.Code == PreflightCodes.ErrorSelectionNameEmpty)
            .ToArray();
        Assert.Equal(2, errors.Length);
        Assert.All(errors, error =>
        {
            Assert.Equal(path, error.Path);
            Assert.Equal(id, error.Id);
            Assert.Contains("empty compact-normalized key ''", error.Message, StringComparison.Ordinal);
        });
        Assert.Contains(errors, error => error.Message.Contains("register 'formal'", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Message.Contains("register 'informal'", StringComparison.Ordinal));
    }

    private static void AssertDuplicateSelectionNameKeys(
        PreflightResult result,
        string path,
        string id,
        string normalizedKeyMessage,
        string originalPath)
    {
        var errors = result.Errors
            .Where(error => error.Code == PreflightCodes.ErrorSelectionNameDuplicate)
            .ToArray();
        Assert.Equal(2, errors.Length);
        Assert.All(errors, error =>
        {
            Assert.Equal(path, error.Path);
            Assert.Equal(id, error.Id);
            Assert.Contains(normalizedKeyMessage, error.Message, StringComparison.Ordinal);
            Assert.Contains(originalPath, error.Message, StringComparison.Ordinal);
        });
    }

    private static ApplicationDescriptor CreateApplication(string applicationId, string displayName, string formDisplayName) => new()
    {
        ApplicationId = applicationId,
        DisplayName = new LocalizedText { ["de"] = displayName },
        Description = new LocalizedText { ["de"] = $"Description for {applicationId}" },
        SupportedLanguages = ["de"],
        DefaultLanguage = "de",
        Forms = [CreateForm($"{applicationId}-form", formDisplayName)]
    };

    private static FormDescriptor CreateForm(string formId, string displayName) => new()
    {
        FormId = FormId.From(formId),
        DisplayName = new LocalizedText { ["de"] = displayName },
        Description = new LocalizedText { ["de"] = $"Description for {formId}" },
        LatestContractVersion = "1",
        AvailableContractVersions = ["1"]
    };
}
