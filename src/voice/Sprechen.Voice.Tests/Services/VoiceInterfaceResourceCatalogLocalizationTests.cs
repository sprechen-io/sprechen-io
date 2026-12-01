using Sprechen.Speech.App.Contracts.Dialogs.VoiceInterface;
using Sprechen.Speech.App.Contracts.Services;
using Xunit;
using static Sprechen.Voice.Tests.Services.VoiceInterfaceResourceCatalog;

namespace Sprechen.Voice.Tests.Services;

[Collection(nameof(VoiceInterfaceResourceCatalogAlignmentTests))]
public sealed class VoiceInterfaceResourceCatalogLocalizationTests
{
    [Fact]
    public void EmbeddedVoiceResourceCatalog_ContainsWakeWordSetupPromptWithActivationPlaceholdersOnly()
    {
        var localizedTexts = LoadLocalizedTexts(VoiceInterfaceResourceIds.SessionSetupWakeWordsPrompt);

        foreach (var text in localizedTexts.Values)
        {
            Assert.Contains("{wakeWords}", text, StringComparison.Ordinal);
            Assert.Contains("{yes}", text, StringComparison.Ordinal);
            Assert.Contains("{no}", text, StringComparison.Ordinal);
            Assert.DoesNotContain("{requiredPrefix}", text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void EmbeddedVoiceResourceCatalog_ContainsReadyWithWakeWordsResourceWithWakeWordsPlaceholderForAllLanguages()
    {
        var localizedTexts = LoadLocalizedTexts(VoiceInterfaceResourceIds.SpeechCaptureStatusReadyWithWakeWords);

        foreach (var language in VoiceInterfaceModelCatalog.SupportedLanguages)
        {
            Assert.True(localizedTexts.TryGetValue(language, out var text), $"Missing language '{language}'.");
            Assert.Contains("{wakeWords}", text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void EmbeddedVoiceResourceCatalog_ContainsLanguageNameResourcesForAllSupportedLanguages()
    {
        var resolver = new VoiceLanguageNameResourceIdResolver();
        foreach (var language in VoiceInterfaceModelCatalog.SupportedLanguages)
        {
            var localizedTexts = LoadLocalizedTexts(resolver.Resolve(language));
            foreach (var text in localizedTexts.Values)
            {
                Assert.False(string.IsNullOrWhiteSpace(text));
            }
        }
    }

    [Fact]
    public void EmbeddedVoiceResourceCatalog_ContainsFormSurfaceSummaryTemplatesWithRequiredPlaceholders()
    {
        var languageSummaryTexts = LoadLocalizedTexts(VoiceInterfaceResourceIds.FormSurfaceLanguageSummary);

        foreach (var text in languageSummaryTexts.Values)
        {
            Assert.Contains("{languageName}", text, StringComparison.Ordinal);
        }

        var focusedFieldTexts = LoadLocalizedTexts(VoiceInterfaceResourceIds.FormSurfaceFocusedFieldSummary);

        foreach (var text in focusedFieldTexts.Values)
        {
            Assert.Contains("{fieldLabel}", text, StringComparison.Ordinal);
        }
    }
}
