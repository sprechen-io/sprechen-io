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

        var fallback = new VoiceDialogSettings
        {
            NoInputTimeoutMs = 10000,
            MaxRetries = 3,
            ConfirmationPolicy = ConfirmationPolicy.Always,
            SttMinConfidenceToAccept = 85,
            SttMinConfidenceToConfirm = 65,
            SpeechRate = 1.0,
            PauseBetweenItemsMs = 500,
            CancelRefractoryMs = 2000,
            AllowBargeIn = false,
            PolitenessLevel = PolitenessLevel.Formal,
            ProgressCalculationBasis = ProgressCalculationBasis.AllFields
        };

        var result = primary.MergeWith(fallback);

        Assert.Equal(5000, result.NoInputTimeoutMs);
        Assert.Equal(2, result.MaxRetries);
        Assert.Equal(ConfirmationPolicy.Never, result.ConfirmationPolicy);
        Assert.Equal(90, result.SttMinConfidenceToAccept);
        Assert.Equal(70, result.SttMinConfidenceToConfirm);
        Assert.Equal(1.5, result.SpeechRate);
        Assert.Equal(200, result.PauseBetweenItemsMs);
        Assert.Equal(3000, result.CancelRefractoryMs);
        Assert.True(result.AllowBargeIn.HasValue && result.AllowBargeIn.Value);
        Assert.Equal(PolitenessLevel.Informal, result.PolitenessLevel);
        Assert.Equal(ProgressCalculationBasis.RequiredFieldsOnly, result.ProgressCalculationBasis);
    }

    [Fact]
    public void MergeWith_WhenPrimaryValuesNull_UsesFallbackValues()
    {
        var primary = new VoiceDialogSettings();

        var fallback = new VoiceDialogSettings
        {
            NoInputTimeoutMs = 10000,
            MaxRetries = 3,
            ConfirmationPolicy = ConfirmationPolicy.Always,
            SttMinConfidenceToAccept = 85,
            SttMinConfidenceToConfirm = 65,
            SpeechRate = 1.0,
            PauseBetweenItemsMs = 500,
            CancelRefractoryMs = 2000,
            AllowBargeIn = true,
            PolitenessLevel = PolitenessLevel.Formal,
            ProgressCalculationBasis = ProgressCalculationBasis.AllFields
        };

        var result = primary.MergeWith(fallback);

        Assert.Equal(10000, result.NoInputTimeoutMs);
        Assert.Equal(3, result.MaxRetries);
        Assert.Equal(ConfirmationPolicy.Always, result.ConfirmationPolicy);
        Assert.Equal(85, result.SttMinConfidenceToAccept);
        Assert.Equal(65, result.SttMinConfidenceToConfirm);
        Assert.Equal(1.0, result.SpeechRate);
        Assert.Equal(500, result.PauseBetweenItemsMs);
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

        var fallback = new VoiceDialogSettings
        {
            NoInputTimeoutMs = 10000,
            MaxRetries = 3,
            ConfirmationPolicy = ConfirmationPolicy.Always,
            SttMinConfidenceToAccept = 85,
            SttMinConfidenceToConfirm = 65,
            SpeechRate = 1.0,
            PauseBetweenItemsMs = 500,
            CancelRefractoryMs = 2500,
            AllowBargeIn = true,
            PolitenessLevel = PolitenessLevel.Formal,
            ProgressCalculationBasis = ProgressCalculationBasis.FieldGroupBased
        };

        var result = primary.MergeWith(fallback);

        Assert.Equal(5000, result.NoInputTimeoutMs);
        Assert.Equal(3, result.MaxRetries);
        Assert.Equal(ConfirmationPolicy.Ambiguous, result.ConfirmationPolicy);
        Assert.Equal(90, result.SttMinConfidenceToAccept);
        Assert.Equal(65, result.SttMinConfidenceToConfirm);
        Assert.Equal(1.0, result.SpeechRate);
        Assert.Equal(500, result.PauseBetweenItemsMs);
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
}
