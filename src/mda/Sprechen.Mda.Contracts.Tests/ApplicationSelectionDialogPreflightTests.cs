using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormsCatalogPreflightAssertions;
using static Sprechen.Mda.Contracts.Tests.FormsCatalogPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

public sealed class ApplicationSelectionDialogPreflightTests
{
    [Fact]
    public void Validate_WhenPromptIdsDifferOnlyByCase_ReturnsDuplicateError()
    {
        var model = CreateSelectionDialog();
        model.Prompts.Add(CreatePrompt("APP.HELP", "hilfe erneut"));

        var result = ApplicationSelectionDialogPreflight.Validate(model);

        AssertInvalidPreflight(result, PreflightCodes.ErrorIdDuplicate, "$.prompts[5].promptId", "APP.HELP");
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

        AssertInvalidPreflight(result, PreflightCodes.ErrorIdDuplicate, "$.intents[1]", CatalogVoiceIntentId.Search);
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
        var prompt = FindRequiredPrompt(model, missingPromptId);
        Assert.True(model.Prompts.Remove(prompt));

        AssertRequiredPromptMissing(model, missingPromptId);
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
        var prompt = FindRequiredPrompt(model, requiredPromptId);
        prompt.PromptId = requiredPromptId.ToUpperInvariant();

        AssertRequiredPromptMissing(model, requiredPromptId);
    }

    private static CatalogVoicePrompt FindRequiredPrompt(ApplicationSelectionDialog model, string promptId) =>
        Assert.Single(model.Prompts, candidate =>
            string.Equals(candidate.PromptId, promptId, StringComparison.Ordinal));

    private static void AssertRequiredPromptMissing(ApplicationSelectionDialog model, string promptId)
    {
        var result = ApplicationSelectionDialogPreflight.Validate(model);

        AssertInvalidPreflight(result, PreflightCodes.ErrorRefMissing, "$.prompts", promptId);
    }
}
