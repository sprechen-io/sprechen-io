using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class WakeWordProviderTests
{
    [Fact]
    public async Task GetWakeWordInventoryAsync_WhenOverridePresent_ReturnsCanonicalOnlyOverrideInventory()
    {
        var result = await LoadInventoryAsync(
            "de",
            new ValueTask<string[]>(new[] { "alpha", "beta" }));

        Assert.Equal(["alpha", "beta"], result.ActivationForms);
        Assert.Empty(result.RecognitionOnlyActivationForms);
    }

    [Fact]
    public async Task GetWakeWordInventoryAsync_WhenOverrideLoadFails_FallsBackToModelWakeWords()
    {
        var result = await LoadInventoryAsync(
            "de",
            ValueTask.FromException<string[]>(new InvalidOperationException("boom")));

        Assert.Equal(VoiceInterfaceModelCatalog.WakeWord.GetActivationFormsForLanguage("de"), result.ActivationForms);
    }

    [Fact]
    public async Task GetWakeWordInventoryAsync_WhenOverrideMissing_ReturnsModeledInventories()
    {
        var result = await LoadInventoryAsync(
            "de",
            new ValueTask<string[]>(Array.Empty<string>()));

        Assert.Equal(VoiceInterfaceModelCatalog.WakeWord.GetActivationFormsForLanguage("de"), result.ActivationForms);
        Assert.Equal(
            VoiceInterfaceModelCatalog.WakeWord.GetRecognitionOnlyActivationFormsForLanguage("de"),
            result.RecognitionOnlyActivationForms);
    }

    [Fact]
    public async Task GetWakeWordInventoryAsync_WhenOverrideMissing_ReturnsModelFallback()
    {
        var result = await LoadInventoryAsync(
            "de",
            new ValueTask<string[]>(Array.Empty<string>()));

        Assert.Equal(VoiceInterfaceModelCatalog.WakeWord.GetActivationFormsForLanguage("de"), result.ActivationForms);
    }

    [Fact]
    public async Task GetWakeWordInventoryAsync_WhenRequestedLanguageUnsupported_FallsBackToModeledDefaultLanguage()
    {
        var result = await LoadInventoryAsync(
            "zz",
            new ValueTask<string[]>(Array.Empty<string>()));

        Assert.Equal(VoiceInterfaceModelCatalog.WakeWord.GetActivationFormsForLanguage(VoiceInterfaceModelCatalog.DefaultLanguage), result.ActivationForms);
    }

    private static Task<WakeWordInventory> LoadInventoryAsync(string isoCode, ValueTask<string[]> overrideResult)
    {
        var voiceSettings = new Mock<IVoiceActivationSettings>(MockBehavior.Strict);
        voiceSettings
            .Setup(settings => settings.GetWakeWordActivationFormsOverrideAsync(It.IsAny<CancellationToken>()))
            .Returns(overrideResult);

        var provider = new WakeWordProvider(voiceSettings.Object, NullLogger<WakeWordProvider>.Instance);
        return provider.GetWakeWordInventoryAsync(isoCode, CancellationToken.None);
    }
}
