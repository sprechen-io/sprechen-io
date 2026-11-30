using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormsCatalogPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

public sealed class ApplicationSelectionDialogPreflightTests
{
    [Fact]
    public void Validate_WhenPromptIdsDifferOnlyByCase_ReturnsDuplicateError()
    {
        var model = CreateSelectionDialog();
        model.Prompts.Add(new CatalogVoicePrompt
        {
            PromptId = "APP.HELP",
            Text = new LocalizedText { ["de"] = "hilfe erneut" }
        });

        var result = ApplicationSelectionDialogPreflight.Validate(model);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, error =>
            error.Code == PreflightCodes.ErrorIdDuplicate
            && error.Id == "APP.HELP"
            && error.Path == "$.prompts[5].promptId");
    }

    [Fact]
    public void Validate_WhenIntentIdIsSharedAcrossDifferentMatchModes_ReturnsOk()
    {
        var model = CreateSelectionDialog();
        model.Intents =
        [
            CreateIntent(CatalogVoiceIntentId.Search, CatalogVoiceIntentMatchMode.Phrase, "suche"),
            CreateIntent(CatalogVoiceIntentId.Search, CatalogVoiceIntentMatchMode.Prefix, "suche nach")
        ];

        var result = ApplicationSelectionDialogPreflight.Validate(model);

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_WhenIntentIdAndMatchModeAreDuplicated_ReturnsError()
    {
        var model = CreateSelectionDialog();
        model.Intents =
        [
            CreateIntent(CatalogVoiceIntentId.Search, CatalogVoiceIntentMatchMode.Prefix, "suche"),
            CreateIntent(CatalogVoiceIntentId.Search, CatalogVoiceIntentMatchMode.Prefix, "suche nach")
        ];

        var result = ApplicationSelectionDialogPreflight.Validate(model);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, error =>
            error.Code == PreflightCodes.ErrorIdDuplicate
            && error.Id == CatalogVoiceIntentId.Search
            && error.Path == "$.intents[1]");
    }

    [Theory]
    [InlineData(ApplicationSelectionRequiredPromptId.AppConfirmationRepeat)]
    [InlineData(ApplicationSelectionRequiredPromptId.FormConfirmationRepeat)]
    [InlineData(ApplicationSelectionRequiredPromptId.AppReListen)]
    [InlineData(ApplicationSelectionRequiredPromptId.FormReListen)]
    public void Validate_WhenRequiredConfirmationRepeatPromptIsMissing_ReturnsReferenceError(
        string missingPromptId)
    {
        var model = CreateSelectionDialog();
        var prompt = Assert.Single(model.Prompts, candidate =>
            string.Equals(candidate.PromptId, missingPromptId, StringComparison.Ordinal));
        Assert.True(model.Prompts.Remove(prompt));

        var result = ApplicationSelectionDialogPreflight.Validate(model);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, error =>
            error.Code == PreflightCodes.ErrorRefMissing
            && error.Id == missingPromptId
            && error.Path == "$.prompts");
    }

    [Theory]
    [InlineData(ApplicationSelectionRequiredPromptId.AppConfirmationRepeat)]
    [InlineData(ApplicationSelectionRequiredPromptId.FormConfirmationRepeat)]
    [InlineData(ApplicationSelectionRequiredPromptId.AppReListen)]
    [InlineData(ApplicationSelectionRequiredPromptId.FormReListen)]
    public void Validate_WhenRequiredConfirmationRepeatPromptHasWrongCase_ReturnsReferenceError(
        string requiredPromptId)
    {
        var model = CreateSelectionDialog();
        var prompt = Assert.Single(model.Prompts, candidate =>
            string.Equals(candidate.PromptId, requiredPromptId, StringComparison.Ordinal));
        prompt.PromptId = requiredPromptId.ToUpperInvariant();

        var result = ApplicationSelectionDialogPreflight.Validate(model);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, error =>
            error.Code == PreflightCodes.ErrorRefMissing
            && error.Id == requiredPromptId
            && error.Path == "$.prompts");
    }
}
