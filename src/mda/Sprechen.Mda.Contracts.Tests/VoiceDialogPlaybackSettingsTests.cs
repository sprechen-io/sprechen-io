using Sprechen.Mda.Contracts.V1.Catalog;
using Xunit;

namespace Sprechen.Mda.Contracts.Tests;

[Collection(VoiceDialogSettingsCollection.Name)]
public sealed class VoiceDialogPlaybackSettingsTests
{
    [Fact]
    public void GetSpeechRate_WhenNotSet_ReturnsDefault()
    {
        var settings = new VoiceDialogSettings();

        Assert.Equal(1.0, settings.GetSpeechRate());
        Assert.Equal(1.5, settings.GetSpeechRate(1.5));
    }

    [Fact]
    public void GetSpeechRate_WhenSet_ReturnsValue()
    {
        var settings = new VoiceDialogSettings { SpeechRate = 0.8 };

        Assert.Equal(0.8, settings.GetSpeechRate());
        Assert.Equal(0.8, settings.GetSpeechRate(1.5));
    }

    [Fact]
    public void GetPauseBetweenItemsMs_WhenNotSet_ReturnsDefault()
    {
        var settings = new VoiceDialogSettings();

        Assert.Equal(500, settings.GetPauseBetweenItemsMs());
        Assert.Equal(1000, settings.GetPauseBetweenItemsMs(1000));
    }

    [Fact]
    public void GetPauseBetweenItemsMs_WhenSet_ReturnsValue()
    {
        var settings = new VoiceDialogSettings { PauseBetweenItemsMs = 300 };

        Assert.Equal(300, settings.GetPauseBetweenItemsMs());
        Assert.Equal(300, settings.GetPauseBetweenItemsMs(1000));
    }

    [Fact]
    public void GetAllowBargeIn_WhenNotSet_ReturnsDefaultFalse()
    {
        var settings = new VoiceDialogSettings();

        Assert.False(settings.GetAllowBargeIn());
        Assert.True(settings.GetAllowBargeIn(defaultValue: true));
    }

    [Fact]
    public void GetAllowBargeIn_WhenSet_ReturnsValue()
    {
        var settings = new VoiceDialogSettings { AllowBargeIn = true };

        Assert.True(settings.GetAllowBargeIn());
        Assert.True(settings.GetAllowBargeIn(defaultValue: false));
    }
}
