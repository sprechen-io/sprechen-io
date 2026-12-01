using Sprechen.Mda.Contracts.V1.Catalog;
using Xunit;

namespace Sprechen.Mda.Contracts.Tests;

[Collection(VoiceDialogSettingsCollection.Name)]
public sealed class VoiceDialogConfirmationSettingsTests
{
    [Fact]
    public void GetConfirmationPolicy_WhenNotSet_ReturnsDefault()
    {
        var settings = new VoiceDialogSettings();

        Assert.Equal(ConfirmationPolicy.Always, settings.GetConfirmationPolicy());
        Assert.Equal(ConfirmationPolicy.Never, settings.GetConfirmationPolicy(ConfirmationPolicy.Never));
    }

    [Fact]
    public void GetConfirmationPolicy_WhenSet_ReturnsValue()
    {
        var settings = new VoiceDialogSettings { ConfirmationPolicy = ConfirmationPolicy.Ambiguous };

        Assert.Equal(ConfirmationPolicy.Ambiguous, settings.GetConfirmationPolicy());
        Assert.Equal(ConfirmationPolicy.Ambiguous, settings.GetConfirmationPolicy(ConfirmationPolicy.Never));
    }

    [Fact]
    public void GetSttMinConfidenceToAccept_WhenNotSet_ReturnsCanonicalDefault()
    {
        var settings = new VoiceDialogSettings();

        Assert.Equal(
            CatalogVoiceDialogSettingBounds.SttMinConfidenceToAcceptDefault,
            settings.GetSttMinConfidenceToAccept());
        Assert.Equal(90, settings.GetSttMinConfidenceToAccept(90));
    }

    [Fact]
    public void GetSttMinConfidenceToAccept_WhenSet_ReturnsValue()
    {
        var settings = new VoiceDialogSettings { SttMinConfidenceToAccept = 91 };

        Assert.Equal(91, settings.GetSttMinConfidenceToAccept());
        Assert.Equal(91, settings.GetSttMinConfidenceToAccept(90));
    }

    [Fact]
    public void GetSttMinConfidenceToConfirm_WhenNotSet_ReturnsCanonicalDefault()
    {
        var settings = new VoiceDialogSettings();

        Assert.Equal(
            CatalogVoiceDialogSettingBounds.SttMinConfidenceToConfirmDefault,
            settings.GetSttMinConfidenceToConfirm());
        Assert.Equal(70, settings.GetSttMinConfidenceToConfirm(70));
    }

    [Fact]
    public void GetSttMinConfidenceToConfirm_WhenSet_ReturnsValue()
    {
        var settings = new VoiceDialogSettings { SttMinConfidenceToConfirm = 71 };

        Assert.Equal(71, settings.GetSttMinConfidenceToConfirm());
        Assert.Equal(71, settings.GetSttMinConfidenceToConfirm(70));
    }
}
