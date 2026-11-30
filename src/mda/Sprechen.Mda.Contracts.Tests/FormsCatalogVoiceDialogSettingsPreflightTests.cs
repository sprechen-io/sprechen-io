using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Preflight;
using Xunit;
using static Sprechen.Mda.Contracts.Tests.FormsCatalogPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

public sealed class FormsCatalogVoiceDialogSettingsPreflightTests
{
    [Fact]
    public void Validate_WhenVoiceDialogSettingsInvalid_ReturnsError()
    {
        var catalog = CreateValidCatalog();
        catalog.VoiceDialogSettings = new VoiceDialogSettings
        {
            NoInputTimeoutMs = 100,
            MaxRetries = 100,
            SpeechRate = 5.0,
            PauseBetweenItemsMs = 10000,
            CancelRefractoryMs = 10001,
            PolitenessLevel = (PolitenessLevel)123,
            ProgressCalculationBasis = (ProgressCalculationBasis)123
        };

        var result = FormsCatalogPreflight.Validate(catalog);

        Assert.False(result.Ok);
        Assert.Equal(7, result.Errors.Count);
        Assert.All(result.Errors, e => Assert.Equal(PreflightCodes.ErrorSettingsInvalid, e.Code));
        Assert.All(result.Errors, e => Assert.Equal("catalog", e.Id));

        Assert.Contains(result.Errors, e => e.Path == "$.voiceDialogSettings.noInputTimeoutMs");
        Assert.Contains(result.Errors, e => e.Path == "$.voiceDialogSettings.maxRetries");
        Assert.Contains(result.Errors, e => e.Path == "$.voiceDialogSettings.speechRate");
        Assert.Contains(result.Errors, e => e.Path == "$.voiceDialogSettings.pauseBetweenItemsMs");
        Assert.Contains(result.Errors, e => e.Path == "$.voiceDialogSettings.cancelRefractoryMs");
        Assert.Contains(result.Errors, e => e.Path == "$.voiceDialogSettings.politenessLevel");
        Assert.Contains(result.Errors, e => e.Path == "$.voiceDialogSettings.progressCalculationBasis");
    }

    [Fact]
    public void Validate_WhenApplicationVoiceDialogSettingsInvalid_ReturnsError()
    {
        var catalog = CreateValidCatalog();
        catalog.Applications[0].VoiceDialogSettings = new VoiceDialogSettings
        {
            NoInputTimeoutMs = 100
        };

        var result = FormsCatalogPreflight.Validate(catalog);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, e =>
            e.Code == PreflightCodes.ErrorSettingsInvalid &&
            e.Id == "app1" &&
            e.Path == "$.applications[0].voiceDialogSettings.noInputTimeoutMs");
    }

    [Theory]
    [InlineData(-1, null, "sttMinConfidenceToAccept")]
    [InlineData(101, null, "sttMinConfidenceToAccept")]
    [InlineData(null, -1, "sttMinConfidenceToConfirm")]
    [InlineData(null, 101, "sttMinConfidenceToConfirm")]
    public void Validate_WhenSelectionConfidenceThresholdOutsidePercentRange_ReturnsError(
        int? acceptThreshold,
        int? confirmThreshold,
        string invalidProperty)
    {
        var catalog = CreateValidCatalog();
        catalog.VoiceDialogSettings = CreateConfidenceSettings(acceptThreshold, confirmThreshold);

        var result = FormsCatalogPreflight.Validate(catalog);

        AssertInvalidCatalogConfidenceThreshold(result, $"$.voiceDialogSettings.{invalidProperty}");
    }

    [Theory]
    [InlineData(64, 65)]
    [InlineData(50, null)]
    [InlineData(null, 90)]
    public void Validate_WhenEffectiveSelectionConfidenceThresholdsAreInverted_ReturnsError(
        int? acceptThreshold,
        int? confirmThreshold)
    {
        var catalog = CreateValidCatalog();
        catalog.VoiceDialogSettings = CreateConfidenceSettings(acceptThreshold, confirmThreshold);

        var result = FormsCatalogPreflight.Validate(catalog);

        AssertInvalidCatalogConfidenceThreshold(result, "$.voiceDialogSettings.sttMinConfidenceToConfirm");
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(85, null)]
    [InlineData(null, 65)]
    [InlineData(85, 65)]
    [InlineData(100, 100)]
    public void Validate_WhenSelectionConfidenceThresholdsAreOrderedWithinPercentRange_ReturnsOk(
        int? acceptThreshold,
        int? confirmThreshold)
    {
        var catalog = CreateValidCatalog();
        catalog.VoiceDialogSettings = CreateConfidenceSettings(acceptThreshold, confirmThreshold);

        var result = FormsCatalogPreflight.Validate(catalog);

        AssertValidConfidenceThresholds(result);
    }

    [Theory]
    [InlineData(95, null, null, 90)]
    [InlineData(null, 50, 55, null)]
    public void Validate_WhenApplicationConfidenceThresholdInheritsCatalogPartner_ReturnsOk(
        int? catalogAcceptThreshold,
        int? catalogConfirmThreshold,
        int? applicationAcceptThreshold,
        int? applicationConfirmThreshold)
    {
        var catalog = CreateValidCatalog();
        catalog.VoiceDialogSettings = CreateConfidenceSettings(catalogAcceptThreshold, catalogConfirmThreshold);
        catalog.Applications[0].VoiceDialogSettings = CreateConfidenceSettings(applicationAcceptThreshold, applicationConfirmThreshold);

        var result = FormsCatalogPreflight.Validate(catalog);

        AssertValidConfidenceThresholds(result);
    }

    [Fact]
    public void Validate_WhenPauseBetweenItemsMsIsSchemaMaximum_ReturnsOk()
    {
        var catalog = CreateValidCatalog();
        catalog.VoiceDialogSettings = new VoiceDialogSettings
        {
            PauseBetweenItemsMs = CatalogVoiceDialogSettingBounds.PauseBetweenItemsMsMax
        };

        var result = FormsCatalogPreflight.Validate(catalog);

        Assert.True(result.Ok);
        Assert.DoesNotContain(result.Errors, error => error.Path == "$.voiceDialogSettings.pauseBetweenItemsMs");
    }

    [Fact]
    public void Validate_WhenPauseBetweenItemsMsExceedsSchemaMaximum_ReturnsError()
    {
        var catalog = CreateValidCatalog();
        catalog.VoiceDialogSettings = new VoiceDialogSettings
        {
            PauseBetweenItemsMs = CatalogVoiceDialogSettingBounds.PauseBetweenItemsMsMax + 1
        };

        var result = FormsCatalogPreflight.Validate(catalog);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, error =>
            error.Code == PreflightCodes.ErrorSettingsInvalid
            && error.Path == "$.voiceDialogSettings.pauseBetweenItemsMs");
    }

    [Fact]
    public void Validate_WhenCancelRefractoryMsExceedsSchemaMaximum_ReturnsError()
    {
        var catalog = CreateValidCatalog();
        catalog.VoiceDialogSettings = new VoiceDialogSettings
        {
            CancelRefractoryMs = CatalogVoiceDialogSettingBounds.CancelRefractoryMsMax + 1
        };

        var result = FormsCatalogPreflight.Validate(catalog);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, error =>
            error.Code == PreflightCodes.ErrorSettingsInvalid
            && error.Path == "$.voiceDialogSettings.cancelRefractoryMs");
    }

    private static VoiceDialogSettings CreateConfidenceSettings(int? acceptThreshold, int? confirmThreshold) => new()
    {
        SttMinConfidenceToAccept = acceptThreshold,
        SttMinConfidenceToConfirm = confirmThreshold
    };

    private static void AssertInvalidCatalogConfidenceThreshold(PreflightResult result, string path)
    {
        Assert.False(result.Ok);
        Assert.Contains(result.Errors, error =>
            error.Code == PreflightCodes.ErrorSettingsInvalid
            && error.Id == "catalog"
            && error.Path == path);
    }

    private static void AssertValidConfidenceThresholds(PreflightResult result)
    {
        Assert.True(result.Ok);
        Assert.DoesNotContain(result.Errors, error => error.Code == PreflightCodes.ErrorSettingsInvalid);
    }
}
