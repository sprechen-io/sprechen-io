using Sprechen.Mda.Contracts.V1.Catalog;
using Xunit;

namespace Sprechen.Mda.Contracts.Tests;

[Collection(VoiceDialogSettingsCollection.Name)]
public sealed class VoiceDialogPolitenessSettingsTests
{
    [Fact]
    public void GetPolitenessLevel_WhenNotSet_ReturnsDefault()
    {
        var settings = new VoiceDialogSettings();

        Assert.Equal(PolitenessLevel.Formal, settings.GetPolitenessLevel());
        Assert.Equal(PolitenessLevel.Informal, settings.GetPolitenessLevel(PolitenessLevel.Informal));
    }

    [Fact]
    public void GetPolitenessLevel_WhenSet_ReturnsValue()
    {
        var settings = new VoiceDialogSettings { PolitenessLevel = PolitenessLevel.Informal };

        Assert.Equal(PolitenessLevel.Informal, settings.GetPolitenessLevel());
        Assert.Equal(PolitenessLevel.Informal, settings.GetPolitenessLevel(PolitenessLevel.Formal));
    }
}
