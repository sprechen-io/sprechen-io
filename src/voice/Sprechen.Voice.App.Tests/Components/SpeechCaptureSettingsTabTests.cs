using Bunit;
using Moq;
using Sprechen.Web.SpeechComponents;

namespace Sprechen.Voice.App.Tests.Components;

[Collection(nameof(SpeechCaptureSettingsTabTests))]
public sealed class SpeechCaptureSettingsTabTests : TestContext
{
    [Fact]
    public void RendersCurrentValueAndPersistsChanges()
    {
        var settings = new Mock<ISpeechCaptureSilenceDebounceSettings>();
        settings.Setup(s => s.GetSilenceDebounceMsAsync(It.IsAny<CancellationToken>()))
            .Returns(new ValueTask<int>(3000));
        settings.Setup(s => s.SetSilenceDebounceMsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);

        Services.AddSingleton(settings.Object);
        Services.AddSingleton(Mock.Of<ISpeechCaptureAmplitudeThresholdSettings>());

        var cut = Render<SpeechCaptureSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("3000 ms", cut.Markup, StringComparison.Ordinal);
        });

        cut.Find("input[type=range]").Change("3500");

        settings.Verify(s => s.SetSilenceDebounceMsAsync(3500, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void OnSilenceDebounceChangedAsync_WhenValueIsInvalid_ShowsError()
    {
        var settings = new Mock<ISpeechCaptureSilenceDebounceSettings>();
        settings.Setup(s => s.GetSilenceDebounceMsAsync(It.IsAny<CancellationToken>()))
            .Returns(new ValueTask<int>(3000));

        Services.AddSingleton(settings.Object);
        Services.AddSingleton(Mock.Of<ISpeechCaptureAmplitudeThresholdSettings>());

        var cut = Render<SpeechCaptureSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("3000 ms", cut.Markup, StringComparison.Ordinal);
        });

        cut.Find("input[type=range]").Change("not-a-number");

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Value is invalid.", cut.Markup, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void WhenLoadFails_ShowsError()
    {
        var settings = new Mock<ISpeechCaptureSilenceDebounceSettings>();
        settings.Setup(s => s.GetSilenceDebounceMsAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("load failed"));

        Services.AddSingleton(settings.Object);
        Services.AddSingleton(Mock.Of<ISpeechCaptureAmplitudeThresholdSettings>());

        var cut = Render<SpeechCaptureSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("load failed", cut.Find(".alert").TextContent, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void OnSilenceDebounceChangedAsync_WhenPersistFails_ShowsError()
    {
        var settings = new Mock<ISpeechCaptureSilenceDebounceSettings>();
        settings.Setup(s => s.GetSilenceDebounceMsAsync(It.IsAny<CancellationToken>()))
            .Returns(new ValueTask<int>(3000));
        settings.Setup(s => s.SetSilenceDebounceMsAsync(3500, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("persist failed"));

        Services.AddSingleton(settings.Object);
        Services.AddSingleton(Mock.Of<ISpeechCaptureAmplitudeThresholdSettings>());

        var cut = Render<SpeechCaptureSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("3000 ms", cut.Markup, StringComparison.Ordinal);
        });

        cut.Find("input[type=range]").Change("3500");

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("persist failed", cut.Find(".alert").TextContent, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void ResetAsync_WhenInvoked_ResetsValue()
    {
        var call = 0;
        var settings = new Mock<ISpeechCaptureSilenceDebounceSettings>();
        settings.Setup(s => s.GetSilenceDebounceMsAsync(It.IsAny<CancellationToken>()))
            .Returns(() => new ValueTask<int>(call++ == 0 ? 3500 : 3000));
        settings.Setup(s => s.ResetSilenceDebounceMsAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);

        Services.AddSingleton(settings.Object);
        Services.AddSingleton(Mock.Of<ISpeechCaptureAmplitudeThresholdSettings>());

        var cut = Render<SpeechCaptureSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("3500 ms", cut.Markup, StringComparison.Ordinal);
        });

        cut.Find("button.btn.btn-outline-secondary").Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("3000 ms", cut.Markup, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void ResetAsync_WhenResetFails_ShowsError()
    {
        var settings = new Mock<ISpeechCaptureSilenceDebounceSettings>();
        settings.Setup(s => s.GetSilenceDebounceMsAsync(It.IsAny<CancellationToken>()))
            .Returns(new ValueTask<int>(3500));
        settings.Setup(s => s.ResetSilenceDebounceMsAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("reset failed"));

        Services.AddSingleton(settings.Object);
        Services.AddSingleton(Mock.Of<ISpeechCaptureAmplitudeThresholdSettings>());

        var cut = Render<SpeechCaptureSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("3500 ms", cut.Markup, StringComparison.Ordinal);
        });

        cut.Find("button.btn.btn-outline-secondary").Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("reset failed", cut.Find(".alert").TextContent, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void RendersTheModeledFloor_WhenTheSettingWasNeverWritten()
    {
        // Der Wert 0 steht für eine ungesetzte Einstellung und liegt außerhalb des wählbaren Bereichs.
        // Deshalb zeigt der Regler stattdessen seinen konfigurierten Mindestwert.
        var settings = new Mock<ISpeechCaptureSilenceDebounceSettings>();
        settings.SetupGet(s => s.SilenceDebounceMsMin).Returns(500);
        settings.SetupGet(s => s.SilenceDebounceMsMax).Returns(6000);
        settings.SetupGet(s => s.SilenceDebounceMsStep).Returns(100);
        settings.SetupGet(s => s.SilenceDebounceMsMid).Returns(3000);
        settings.Setup(s => s.GetSilenceDebounceMsAsync(It.IsAny<CancellationToken>()))
            .Returns(new ValueTask<int>(0));

        Services.AddSingleton(settings.Object);
        Services.AddSingleton(Mock.Of<ISpeechCaptureAmplitudeThresholdSettings>());

        var cut = Render<SpeechCaptureSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            // Der Mindestwert steht auch in der Skalenbeschriftung; deshalb direkt den Eingabewert prüfen.
            Assert.Equal("500", cut.Find("input.form-range").GetAttribute("value"));
        });
    }
}
