using Sprechen.Mda.Contracts.V1.Catalog;
using Xunit;

namespace Sprechen.Mda.Contracts.Tests;

[Collection(VoiceDialogSettingsCollection.Name)]
public sealed class VoiceDialogInputRecoverySettingsTests
{
    [Fact]
    public void GetNoInputTimeoutMs_WhenNotSet_ReturnsDefault()
    {
        var settings = new VoiceDialogSettings();

        Assert.Equal(10000, settings.GetNoInputTimeoutMs());
        Assert.Equal(5000, settings.GetNoInputTimeoutMs(5000));
    }

    [Fact]
    public void GetNoInputTimeoutMs_WhenSet_ReturnsValue()
    {
        var settings = new VoiceDialogSettings { NoInputTimeoutMs = 8000 };

        Assert.Equal(8000, settings.GetNoInputTimeoutMs());
        Assert.Equal(8000, settings.GetNoInputTimeoutMs(5000));
    }

    [Fact]
    public void GetMaxRetries_WhenNotSet_ReturnsDefault()
    {
        var settings = new VoiceDialogSettings();

        Assert.Equal(3, settings.GetMaxRetries());
        Assert.Equal(5, settings.GetMaxRetries(5));
    }

    [Fact]
    public void GetMaxRetries_WhenSet_ReturnsValue()
    {
        var settings = new VoiceDialogSettings { MaxRetries = 2 };

        Assert.Equal(2, settings.GetMaxRetries());
        Assert.Equal(2, settings.GetMaxRetries(5));
    }

    [Fact]
    public void GetCancelRefractoryMs_WhenNotSet_ReturnsDefault()
    {
        var settings = new VoiceDialogSettings();

        Assert.Equal(2000, settings.GetCancelRefractoryMs());
        Assert.Equal(500, settings.GetCancelRefractoryMs(500));
    }

    [Fact]
    public void GetCancelRefractoryMs_WhenSet_ReturnsValue()
    {
        var settings = new VoiceDialogSettings { CancelRefractoryMs = 300 };

        Assert.Equal(300, settings.GetCancelRefractoryMs());
        Assert.Equal(300, settings.GetCancelRefractoryMs(1000));
    }

    [Fact]
    public void GetCancelRefractoryDuration_WhenSet_ReturnsDuration()
    {
        var settings = new VoiceDialogSettings { CancelRefractoryMs = 750 };

        Assert.Equal(TimeSpan.FromMilliseconds(750), settings.GetCancelRefractoryDuration());
    }
}
