using Sprechen.Speech.App.Contracts.Dialogs.VoiceInterface;
using Xunit;
using static Sprechen.Voice.Tests.Services.VoiceInterfaceResourceCatalog;

namespace Sprechen.Voice.Tests.Services;

[Collection(nameof(VoiceInterfaceResourceCatalogAlignmentTests))]
public sealed class VoiceInterfaceResourceCatalogStartupFailureTests
{
    [Fact]
    public void EmbeddedVoiceResourceCatalog_ContainsStartupFailureResourcesForAllLanguages()
    {
        string[] startupFailureResourceIds =
        [
            VoiceInterfaceResourceIds.SpeechCaptureFailurePermissionDenied,
            VoiceInterfaceResourceIds.SpeechCaptureFailureMicrophoneUnavailable,
            VoiceInterfaceResourceIds.SpeechCaptureFailureGeneric
        ];

        foreach (var resourceId in startupFailureResourceIds)
        {
            var localizedTexts = LoadLocalizedTexts(resourceId);
            foreach (var language in VoiceInterfaceModelCatalog.SupportedLanguages)
            {
                Assert.True(localizedTexts.TryGetValue(language, out var text), $"Resource '{resourceId}' is missing language '{language}'.");
                Assert.False(string.IsNullOrWhiteSpace(text), $"Resource '{resourceId}' has empty text for language '{language}'.");
            }
        }
    }

    [Fact]
    public void EmbeddedVoiceResourceCatalog_GermanPermissionDeniedFailureIncludesSelfHelpRecoveryHint()
    {
        var localizedTexts = LoadLocalizedTexts(VoiceInterfaceResourceIds.SpeechCaptureFailurePermissionDenied);

        Assert.True(localizedTexts.TryGetValue("de", out var german));
        Assert.Contains("Browsereinstellungen", german, StringComparison.Ordinal);
        Assert.Contains("erlauben", german, StringComparison.Ordinal);
    }

    [Fact]
    public void EmbeddedVoiceResourceCatalog_GenericStartupFailureNeverClaimsListeningHasResumed()
    {
        // Nach einem fehlgeschlagenen Start darf der Text keine erneute Zuhörbereitschaft versprechen.
        // Hier werden dafür ausgewählte Wörter ausgeschlossen und der allgemeine Fehlertext abgegrenzt.
        var genericTexts = LoadLocalizedTexts(VoiceInterfaceResourceIds.SpeechCaptureFailureGeneric);
        var defaultTexts = LoadLocalizedTexts(VoiceInterfaceResourceIds.SpeechCaptureFailureDefault);
        IReadOnlyDictionary<string, string> listeningClaims = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["de"] = "Zuhörbereitschaft",
            ["en"] = "listening",
            ["fr"] = "écoute",
            ["es"] = "escuchar",
            ["it"] = "ascolto"
        };

        foreach (var language in VoiceInterfaceModelCatalog.SupportedLanguages)
        {
            Assert.NotEqual(defaultTexts[language], genericTexts[language]);
            Assert.DoesNotContain(
                listeningClaims[language],
                genericTexts[language],
                StringComparison.OrdinalIgnoreCase);
        }
    }
}
