using Sprechen.Speech.App.Contracts.Dialogs.VoiceInterface;
using Sprechen.Voice.App.Services;

namespace Sprechen.Voice.App.Tests.Services;

[Collection(nameof(VoiceSettingsCopyTests))]
public sealed class VoiceSettingsCopyTests
{
    private static readonly VoiceInterfaceLanguageCatalog LanguageCatalog = VoiceInterfaceLanguageCatalog.CreateDefault();

    [Fact]
    public void SettingsChromeTexts_AreAvailableForAllSupportedLanguages()
    {
        var copy = new VoiceSettingsCopy();

        foreach (var isoCode in VoiceInterfaceModelCatalog.SupportedLanguages)
        {
            Assert.False(string.IsNullOrWhiteSpace(copy.General.GetSettingsTitle(isoCode)));
            Assert.False(string.IsNullOrWhiteSpace(copy.Audio.GetTitle(isoCode)));
            Assert.False(string.IsNullOrWhiteSpace(copy.General.GetVoiceTitle(isoCode)));
            Assert.False(string.IsNullOrWhiteSpace(copy.SpeechCapture.GetTitle(isoCode)));
        }
    }

    [Fact]
    public void GetSessionLanguageSummary_UsesDisplayLanguageSpecificLanguageName()
    {
        var copy = new VoiceSettingsCopy();

        var summary = copy.General.GetSessionLanguageSummary(displayIsoCode: "de", languageIsoCode: "en");

        Assert.Contains(LanguageCatalog.ResolveDisplayName("en", "de"), summary, StringComparison.Ordinal);
        Assert.DoesNotContain(LanguageCatalog.ResolveDisplayName("en", "en"), summary, StringComparison.Ordinal);
    }

    [Fact]
    public void GetVoiceActivationLocalOverrideHelp_UsesActivationFormCopy()
    {
        var copy = new VoiceSettingsCopy();

        var help = copy.VoiceActivation.GetLocalOverrideHelp("en");

        Assert.DoesNotContain("{requiredPrefix}", help, StringComparison.Ordinal);
        Assert.Contains("activation form", help, StringComparison.OrdinalIgnoreCase);
    }
}
