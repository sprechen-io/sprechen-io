using Sprechen.Mda.Contracts.V1.Catalog;
using Xunit;

namespace Sprechen.Mda.Contracts.Tests;

[CollectionDefinition(Name)]
public sealed class VoiceDialogSettingsCollection
{
    public const string Name = "Voice dialog settings";
}

[Collection(VoiceDialogSettingsCollection.Name)]
public sealed class VoiceDialogSettingsMergeTests
{
    [Fact]
    public void MergeWith_WhenFallbackIsNull_ReturnsSelf()
    {
        var settings = new VoiceDialogSettings
        {
            NoInputTimeoutMs = 5000,
            MaxRetries = 2
        };

        var result = settings.MergeWith(null);

        Assert.Same(settings, result);
    }

    [Fact]
    public void MergeWith_WhenAllValuesSet_UsesPrimaryValues()
    {
        var primary = new VoiceDialogSettings
        {
            NoInputTimeoutMs = 5000,
            MaxRetries = 2,
            ConfirmationPolicy = ConfirmationPolicy.Never,
            SttMinConfidenceToAccept = 90,
            SttMinConfidenceToConfirm = 70,
            SpeechRate = 1.5,
            PauseBetweenItemsMs = 200,
            CancelRefractoryMs = 3000,
            AllowBargeIn = true,
            PolitenessLevel = PolitenessLevel.Informal,
            ProgressCalculationBasis = ProgressCalculationBasis.RequiredFieldsOnly
        };

        var fallback = CreateFallback(
            allowBargeIn: false,
            cancelRefractoryMs: 2000,
            progressCalculationBasis: ProgressCalculationBasis.AllFields);

        var result = primary.MergeWith(fallback);

        Assert.Equal(5000, result.NoInputTimeoutMs);
        Assert.Equal(2, result.MaxRetries);
        Assert.Equal(ConfirmationPolicy.Never, result.ConfirmationPolicy);
        AssertSpeechSettings(result, minConfidenceToAccept: 90, minConfidenceToConfirm: 70, speechRate: 1.5, pauseBetweenItemsMs: 200);
        Assert.Equal(3000, result.CancelRefractoryMs);
        Assert.True(result.AllowBargeIn.HasValue && result.AllowBargeIn.Value);
        Assert.Equal(PolitenessLevel.Informal, result.PolitenessLevel);
        Assert.Equal(ProgressCalculationBasis.RequiredFieldsOnly, result.ProgressCalculationBasis);
    }

    [Fact]
    public void MergeWith_WhenPrimaryValuesNull_UsesFallbackValues()
    {
        var primary = new VoiceDialogSettings();

        var fallback = CreateFallback(
            allowBargeIn: true,
            cancelRefractoryMs: 2000,
            progressCalculationBasis: ProgressCalculationBasis.AllFields);

        var result = primary.MergeWith(fallback);

        Assert.Equal(10000, result.NoInputTimeoutMs);
        Assert.Equal(3, result.MaxRetries);
        Assert.Equal(ConfirmationPolicy.Always, result.ConfirmationPolicy);
        AssertSpeechSettings(result, minConfidenceToAccept: 85, minConfidenceToConfirm: 65, speechRate: 1.0, pauseBetweenItemsMs: 500);
        Assert.Equal(2000, result.CancelRefractoryMs);
        Assert.True(result.AllowBargeIn.HasValue && result.AllowBargeIn.Value);
        Assert.Equal(PolitenessLevel.Formal, result.PolitenessLevel);
        Assert.Equal(ProgressCalculationBasis.AllFields, result.ProgressCalculationBasis);
    }

    [Fact]
    public void MergeWith_WhenMixedValues_MergesCorrectly()
    {
        var primary = new VoiceDialogSettings
        {
            NoInputTimeoutMs = 5000,
            ConfirmationPolicy = ConfirmationPolicy.Ambiguous,
            SttMinConfidenceToAccept = 90,
            AllowBargeIn = false,
            PolitenessLevel = PolitenessLevel.Informal
        };

        var fallback = CreateFallback(
            allowBargeIn: true,
            cancelRefractoryMs: 2500,
            progressCalculationBasis: ProgressCalculationBasis.FieldGroupBased);

        var result = primary.MergeWith(fallback);

        Assert.Equal(5000, result.NoInputTimeoutMs);
        Assert.Equal(3, result.MaxRetries);
        Assert.Equal(ConfirmationPolicy.Ambiguous, result.ConfirmationPolicy);
        AssertSpeechSettings(result, minConfidenceToAccept: 90, minConfidenceToConfirm: 65, speechRate: 1.0, pauseBetweenItemsMs: 500);
        Assert.Equal(2500, result.CancelRefractoryMs);
        Assert.True(result.AllowBargeIn.HasValue && !result.AllowBargeIn.Value);
        Assert.Equal(PolitenessLevel.Informal, result.PolitenessLevel);
        Assert.Equal(ProgressCalculationBasis.FieldGroupBased, result.ProgressCalculationBasis);
    }

    [Fact]
    public void MergeWith_CarriesAutoAdvanceAfterCommit()
    {
        var primary = new VoiceDialogSettings { AutoAdvanceAfterCommit = false };
        var fallback = new VoiceDialogSettings { AutoAdvanceAfterCommit = true };

        var primaryWins = primary.MergeWith(fallback);
        var fallbackWins = new VoiceDialogSettings().MergeWith(fallback);

        Assert.False(primaryWins.AutoAdvanceAfterCommit);
        Assert.True(fallbackWins.AutoAdvanceAfterCommit);
    }

    private static void AssertSpeechSettings(
        VoiceDialogSettings result,
        int minConfidenceToAccept,
        int minConfidenceToConfirm,
        double speechRate,
        int pauseBetweenItemsMs)
    {
        Assert.Equal(minConfidenceToAccept, result.SttMinConfidenceToAccept);
        Assert.Equal(minConfidenceToConfirm, result.SttMinConfidenceToConfirm);
        Assert.Equal(speechRate, result.SpeechRate);
        Assert.Equal(pauseBetweenItemsMs, result.PauseBetweenItemsMs);
    }

    private static VoiceDialogSettings CreateFallback(
        bool allowBargeIn,
        int cancelRefractoryMs,
        ProgressCalculationBasis progressCalculationBasis)
        => new()
        {
            NoInputTimeoutMs = 10000,
            MaxRetries = 3,
            ConfirmationPolicy = ConfirmationPolicy.Always,
            SttMinConfidenceToAccept = 85,
            SttMinConfidenceToConfirm = 65,
            SpeechRate = 1.0,
            PauseBetweenItemsMs = 500,
            CancelRefractoryMs = cancelRefractoryMs,
            AllowBargeIn = allowBargeIn,
            PolitenessLevel = PolitenessLevel.Formal,
            ProgressCalculationBasis = progressCalculationBasis
        };
}
