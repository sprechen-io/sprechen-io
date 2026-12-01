using Sprechen.Mda.Contracts.V1.Catalog;
using Xunit;

namespace Sprechen.Mda.Contracts.Tests;

[Collection(VoiceDialogSettingsCollection.Name)]
public sealed class VoiceDialogProgressionSettingsTests
{
    [Fact]
    public void GetAutoAdvanceAfterCommit_WhenNotSet_ReturnsDefaultTrue()
    {
        var settings = new VoiceDialogSettings();

        Assert.True(settings.GetAutoAdvanceAfterCommit());
        Assert.False(settings.GetAutoAdvanceAfterCommit(defaultValue: false));
    }

    [Fact]
    public void GetAutoAdvanceAfterCommit_WhenSet_ReturnsValue()
    {
        var settings = new VoiceDialogSettings { AutoAdvanceAfterCommit = false };

        Assert.False(settings.GetAutoAdvanceAfterCommit());
        Assert.False(settings.GetAutoAdvanceAfterCommit(defaultValue: true));
    }

    [Fact]
    public void GetProgressCalculationBasis_WhenNotSet_ReturnsDefault()
    {
        var settings = new VoiceDialogSettings();

        Assert.Equal(ProgressCalculationBasis.AllFields, settings.GetProgressCalculationBasis());
        Assert.Equal(
            ProgressCalculationBasis.RequiredFieldsOnly,
            settings.GetProgressCalculationBasis(ProgressCalculationBasis.RequiredFieldsOnly));
    }

    [Fact]
    public void GetProgressCalculationBasis_WhenSet_ReturnsValue()
    {
        var settings = new VoiceDialogSettings { ProgressCalculationBasis = ProgressCalculationBasis.FieldGroupBased };

        Assert.Equal(ProgressCalculationBasis.FieldGroupBased, settings.GetProgressCalculationBasis());
        Assert.Equal(
            ProgressCalculationBasis.FieldGroupBased,
            settings.GetProgressCalculationBasis(ProgressCalculationBasis.AllFields));
    }
}
