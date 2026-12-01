using Sprechen.Speech.App.Contracts.Dialogs.VoiceInterface;
using Sprechen.Voice.App.Services;

namespace Sprechen.Voice.App.Tests.Services;

[Collection(nameof(VoiceSettingsCopyTests))]
public sealed class VoiceLanguageCopyTests
{
    private static readonly VoiceInterfaceLanguageCatalog LanguageCatalog = VoiceInterfaceLanguageCatalog.CreateDefault();

    [Fact]
    public void GetLanguageEndonym_ReturnsModeledEndonymsForAllSupportedLanguages()
    {
        var copy = new VoiceSettingsCopy();

        foreach (var isoCode in VoiceInterfaceModelCatalog.SupportedLanguages)
        {
            Assert.Equal(
                LanguageCatalog.GetEndonym(LanguageCode.ParseIso6391(isoCode)),
                copy.Languages.GetEndonym(isoCode));
        }
    }

    [Fact]
    public void ResolveDisplayLanguage_FallsBackToModeledDefaultForUnsupportedIsoCode()
    {
        var copy = new VoiceSettingsCopy();

        Assert.Equal(
            VoiceInterfaceModelCatalog.DefaultLanguage,
            copy.Languages.ResolveDisplayLanguage("pt"));
    }
}
