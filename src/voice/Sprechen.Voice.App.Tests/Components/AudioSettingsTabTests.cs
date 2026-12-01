using Bunit;
using Microsoft.AspNetCore.Components;
using Moq;
using Sprechen.Speech.App.Contracts.Dialogs.VoiceInterface;
using Sprechen.Web.SpeechComponents;
using Sprechen.Voice.App.Tests.TestDoubles;

namespace Sprechen.Voice.App.Tests.Components;

public sealed class AudioSettingsTabTests : TestContext
{
    [Fact]
    public void WhenVolumeChanges_UpdatesAudioPlayers()
    {
        var (cut, audioSettings) = RenderVolumeSliderAt40Percent();

        cut.WaitForAssertion(() =>
        {
            var input = cut.Find("#audio-volume");
            Assert.Equal("40", input.GetAttribute("value"));
            Assert.False(input.HasAttribute("disabled"));

            var label = cut.Find("label[for='audio-volume']");
            Assert.Contains("Volume", label.TextContent, StringComparison.Ordinal);
            Assert.Contains("40%", label.TextContent, StringComparison.Ordinal);

            var ticks = cut.Find("div.d-flex.justify-content-between.text-body-secondary.small[aria-hidden='true']");
            Assert.Contains("0%", ticks.TextContent, StringComparison.Ordinal);
            Assert.Contains("50%", ticks.TextContent, StringComparison.Ordinal);
            Assert.Contains("100%", ticks.TextContent, StringComparison.Ordinal);
        });

        cut.Find("#audio-volume").TriggerEvent("oninput", new ChangeEventArgs { Value = "50" });

        cut.WaitForAssertion(() =>
        {
            Assert.Contains(0.5f, audioSettings.SetVolumes);
        });
    }

    [Fact]
    public void WhenGetVolumeThrows_DefaultsTo100Percent()
    {
        var cut = RenderVolumeSlider(new RecordingAudioOutputSettings
        {
            GetVolumeException = new InvalidOperationException("boom"),
        });

        cut.WaitForAssertion(() =>
        {
            var input = cut.Find("#audio-volume");
            Assert.Equal("100", input.GetAttribute("value"));

            Assert.Contains("boom", cut.Markup, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public void WhenVolumeInputIsInvalid_DoesNotInvokeSetVolume()
    {
        var (cut, audioSettings) = RenderVolumeSliderAt40Percent();

        cut.WaitForAssertion(() =>
        {
            var input = cut.Find("#audio-volume");
            Assert.Equal("40", input.GetAttribute("value"));
        });

        cut.Find("#audio-volume").TriggerEvent("oninput", new ChangeEventArgs { Value = "not-a-number" });

        cut.WaitForAssertion(() =>
        {
            var label = cut.Find("label[for='audio-volume']");
            Assert.Contains("40%", label.TextContent, StringComparison.Ordinal);
            Assert.Empty(audioSettings.SetVolumes);
        });
    }

    [Fact]
    public void WhenSetVolumeThrows_ShowsError()
    {
        var cut = RenderVolumeSlider(new RecordingAudioOutputSettings
        {
            Volume = 0.4f,
            SetVolumeException = new InvalidOperationException("boom"),
        });

        cut.Find("#audio-volume").TriggerEvent("oninput", new ChangeEventArgs { Value = "50" });

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("boom", cut.Markup, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public void WhenVolumeTestStarts_InvokesTextToSpeech()
    {
        var tts = new Mock<ITextToSpeechPlayer>();
        var cut = RenderWithCancellableVolumeTest(0.4f, "de", tts);

        cut.WaitForAssertion(() => AssertVolumeTestCanStart(cut));

        StartVolumeTestAndWaitForStopButton(cut);

        cut.WaitForAssertion(() =>
        {
            tts.Verify(p => p.SpeakAsync(It.IsAny<string>(), "de", It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        });

        cut.Find("#audio-volume-test").Click();

        cut.WaitForAssertion(() => AssertVolumeTestCanStart(cut));
    }

    [Fact]
    public void WhenVolumeTestSupportedLanguagesMissing_ShowsErrorAndStopsTest()
    {
        AssertVolumeTestFailure(CreateSupportedLanguagesClient(), "No supported languages");
    }

    [Fact]
    public void WhenVolumeTestLanguageIsUnsupported_UsesDefaultModeledText()
    {
        var tts = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);
        tts.Setup(player => player.SpeakAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<double>(), It.IsAny<CancellationToken>()))
            .Returns((string _, string __, double ___, CancellationToken token) => Task.Delay(TimeSpan.FromDays(1), token));
        var cut = RenderWithCancellableVolumeTest(0.5f, "pt", tts);

        StartVolumeTestAndWaitForStopButton(cut);

        cut.WaitForAssertion(() =>
        {
            tts.Verify(
                player => player.SpeakAsync(
                    ResolveResourceText(VoiceInterfaceResourceIds.SettingsAudioVolumeTest, VoiceInterfaceModelCatalog.DefaultLanguage),
                    "pt",
                    It.IsAny<CancellationToken>()),
                Times.AtLeastOnce);
        });

        cut.Find("#audio-volume-test").Click();

        cut.WaitForAssertion(() =>
        {
            AssertVolumeTestCanStart(cut);
            Assert.DoesNotContain("missing text", cut.Markup, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public void WhenSupportedLanguagesClientThrows_ShowsErrorAndStopsTest()
    {
        AssertVolumeTestFailure(CreateFailingSupportedLanguagesClient(), "boom");
    }

    private (IRenderedComponent<AudioSettingsTab> Component, RecordingAudioOutputSettings Settings)
        RenderVolumeSliderAt40Percent()
    {
        var settings = new RecordingAudioOutputSettings { Volume = 0.4f };
        return (RenderVolumeSlider(settings), settings);
    }

    private IRenderedComponent<AudioSettingsTab> RenderVolumeSlider(IAudioOutputSettings audioSettings)
    {
        return RenderAudioSettings(audioSettings, CreateSupportedLanguagesClient("de"));
    }

    private void AssertVolumeTestFailure(ISupportedLanguagesClient supportedLanguages, string error)
    {
        var cut = RenderAudioSettings(new RecordingAudioOutputSettings { Volume = 0.5f }, supportedLanguages);

        cut.Find("#audio-volume-test").Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains(error, cut.Markup, StringComparison.OrdinalIgnoreCase);
            AssertVolumeTestCanStart(cut);
        });
    }

    private IRenderedComponent<AudioSettingsTab> RenderWithCancellableVolumeTest(
        float volume,
        string isoCode,
        Mock<ITextToSpeechPlayer> tts)
    {
        tts.Setup(player => player.SpeakAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((string _, string __, CancellationToken token) => Task.Delay(TimeSpan.FromDays(1), token));
        return RenderAudioSettings(new RecordingAudioOutputSettings { Volume = volume }, CreateSupportedLanguagesClient(isoCode), tts.Object);
    }

    private IRenderedComponent<AudioSettingsTab> RenderAudioSettings(
        IAudioOutputSettings audioSettings,
        ISupportedLanguagesClient supportedLanguages,
        ITextToSpeechPlayer? tts = null)
    {
        Services.AddSingleton(audioSettings);
        Services.AddSingleton(supportedLanguages);
        Services.AddSingleton(tts ?? Mock.Of<ITextToSpeechPlayer>());
        return Render<AudioSettingsTab>();
    }

    private static ISupportedLanguagesClient CreateFailingSupportedLanguagesClient()
    {
        var client = new Mock<ISupportedLanguagesClient>();
        client
            .Setup(service => service.GetAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("boom"));
        return client.Object;
    }

    private static ISupportedLanguagesClient CreateSupportedLanguagesClient(params string[] isoCodes)
    {
        ArgumentNullException.ThrowIfNull(isoCodes);

        var client = new Mock<ISupportedLanguagesClient>();
        client
            .Setup(provider => provider.GetAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SupportedLanguages(
                isoCodes.FirstOrDefault() ?? VoiceInterfaceModelCatalog.DefaultLanguage,
                isoCodes.Select(isoCode => new SupportedLanguage(isoCode, isoCode)).ToArray()));

        return client.Object;
    }

    private static string ResolveResourceText(string resourceId, string isoCode)
    {
        Assert.True(VoiceInterfaceModelCatalog.Resources.TryGetResourceText(resourceId, isoCode, out var text));
        return text;
    }

    private static void AssertVolumeTestCanStart(IRenderedComponent<AudioSettingsTab> cut)
    {
        var button = cut.Find("#audio-volume-test");
        Assert.Contains("Start volume test", button.TextContent, StringComparison.Ordinal);
    }

    private static void StartVolumeTestAndWaitForStopButton(IRenderedComponent<AudioSettingsTab> cut)
    {
        cut.Find("#audio-volume-test").Click();

        cut.WaitForAssertion(() =>
        {
            var button = cut.Find("#audio-volume-test");
            Assert.Contains("Stop volume test", button.TextContent, StringComparison.Ordinal);
        });
    }
}
