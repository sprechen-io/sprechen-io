using AngleSharp.Dom;
using Bunit;
using Moq;
using Sprechen.Web.SpeechComponents;

namespace Sprechen.Voice.App.Tests.Components;

[Collection(nameof(SpeechCaptureSettingsTabTests))]
public sealed class SpeechCaptureSettingsTabSliderInteractionTests : TestContext
{
    [Fact]
    public void RendersBothSettingsAndPersistsTheirChangesIndependently()
    {
        var (silence, amplitude) = AddSettings(3000, 400);
        var cut = Render<SpeechCaptureSettingsTab>();
        cut.WaitForAssertion(() =>
        {
            var sliders = cut.FindAll("input.form-range");
            Assert.Equal(2, sliders.Count);
            AssertSliderAttributes(sliders[0], value: "3000", min: "500", max: "6000", step: "100");
            AssertSliderAttributes(sliders[1], value: "400", min: "50", max: "2000", step: "10");
        });

        cut.FindAll("input.form-range")[0].Change("3500");
        silence.Verify(owner => owner.SetSilenceDebounceMsAsync(3500, It.IsAny<CancellationToken>()), Times.Once);
        amplitude.Verify(owner => owner.SetSpeechAmplitudeThresholdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        cut.FindAll("input.form-range")[1].Change("450");
        amplitude.Verify(owner => owner.SetSpeechAmplitudeThresholdAsync(450, It.IsAny<CancellationToken>()), Times.Once);
        silence.Verify(owner => owner.SetSilenceDebounceMsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void UnsetSettingsRenderSilenceMinimumAndAmplitudeMidpoint()
    {
        AddSettings(0, 0);
        var cut = Render<SpeechCaptureSettingsTab>();
        cut.WaitForAssertion(() => AssertUnsetSliderValues(cut));
    }

    [Fact]
    public void ResetClearsBothSettingsAndReloadsBothValues()
    {
        var (silence, amplitude) = AddSettings(3500, 800);
        silence.SetupSequence(owner => owner.GetSilenceDebounceMsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(3500).ReturnsAsync(0);
        amplitude.SetupSequence(owner => owner.GetSpeechAmplitudeThresholdAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(800).ReturnsAsync(0);
        var cut = Render<SpeechCaptureSettingsTab>();
        WaitForAmplitudeValue(cut, "800");

        cut.Find("button.btn-outline-secondary").Click();

        cut.WaitForAssertion(() =>
        {
            VerifyResetAndLoads(silence, amplitude, Times.Exactly(2));
            AssertUnsetSliderValues(cut);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AmplitudePortExceptionIsDisplayed(bool duringReset)
    {
        var (silence, amplitude) = AddSettings(3000, 400);
        var failure = new InvalidOperationException("amplitude port failed");
        if (duringReset)
        {
            amplitude.Setup(owner => owner.ResetSpeechAmplitudeThresholdAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(failure);
        }
        else
        {
            amplitude.Setup(owner => owner.SetSpeechAmplitudeThresholdAsync(450, It.IsAny<CancellationToken>()))
                .ThrowsAsync(failure);
        }

        var cut = Render<SpeechCaptureSettingsTab>();
        WaitForAmplitudeValue(cut, "400");
        if (duringReset)
        {
            cut.Find("button.btn-outline-secondary").Click();
        }
        else
        {
            cut.FindAll("input.form-range")[1].Change("450");
        }

        cut.WaitForAssertion(() => Assert.Equal("amplitude port failed", cut.Find(".alert").TextContent));
        if (duringReset)
        {
            VerifyResetAndLoads(silence, amplitude, Times.Once());
        }
    }

    private (Mock<ISpeechCaptureSilenceDebounceSettings> Silence, Mock<ISpeechCaptureAmplitudeThresholdSettings> Amplitude)
        AddSettings(int silenceValue, int amplitudeValue)
    {
        var silence = SpeechCaptureSettingsTabFixture.CreateSilenceDebounceSettings(silenceValue);
        SpeechCaptureSettingsTabFixture.ConfigureSilenceSliderBounds(silence);
        silence.Setup(owner => owner.SetSilenceDebounceMsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).Returns(ValueTask.CompletedTask);
        silence.Setup(owner => owner.ResetSilenceDebounceMsAsync(It.IsAny<CancellationToken>())).Returns(ValueTask.CompletedTask);
        var amplitude = new Mock<ISpeechCaptureAmplitudeThresholdSettings>();
        amplitude.SetupGet(owner => owner.SpeechAmplitudeThresholdMin).Returns(50);
        amplitude.SetupGet(owner => owner.SpeechAmplitudeThresholdMax).Returns(2000);
        amplitude.SetupGet(owner => owner.SpeechAmplitudeThresholdStep).Returns(10);
        amplitude.SetupGet(owner => owner.SpeechAmplitudeThresholdMid).Returns(350);
        amplitude.Setup(owner => owner.GetSpeechAmplitudeThresholdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(amplitudeValue);
        amplitude.Setup(owner => owner.SetSpeechAmplitudeThresholdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).Returns(ValueTask.CompletedTask);
        amplitude.Setup(owner => owner.ResetSpeechAmplitudeThresholdAsync(It.IsAny<CancellationToken>())).Returns(ValueTask.CompletedTask);
        Services.AddSingleton(silence.Object);
        Services.AddSingleton(amplitude.Object);
        return (silence, amplitude);
    }

    private static void VerifyResetAndLoads(
        Mock<ISpeechCaptureSilenceDebounceSettings> silence,
        Mock<ISpeechCaptureAmplitudeThresholdSettings> amplitude,
        Times expectedLoads)
    {
        silence.Verify(owner => owner.ResetSilenceDebounceMsAsync(It.IsAny<CancellationToken>()), Times.Once);
        amplitude.Verify(owner => owner.ResetSpeechAmplitudeThresholdAsync(It.IsAny<CancellationToken>()), Times.Once);
        silence.Verify(owner => owner.GetSilenceDebounceMsAsync(It.IsAny<CancellationToken>()), expectedLoads);
        amplitude.Verify(owner => owner.GetSpeechAmplitudeThresholdAsync(It.IsAny<CancellationToken>()), expectedLoads);
    }

    private static void AssertSliderAttributes(IElement slider, string value, string min, string max, string step)
    {
        Assert.Equal(value, slider.GetAttribute("value"));
        Assert.Equal(min, slider.GetAttribute("min"));
        Assert.Equal(max, slider.GetAttribute("max"));
        Assert.Equal(step, slider.GetAttribute("step"));
    }

    private static void WaitForAmplitudeValue(IRenderedComponent<SpeechCaptureSettingsTab> cut, string expectedValue)
    {
        cut.WaitForAssertion(() =>
            Assert.Equal(expectedValue, cut.FindAll("input.form-range")[1].GetAttribute("value")));
    }

    private static void AssertUnsetSliderValues(IRenderedComponent<SpeechCaptureSettingsTab> cut)
    {
        var sliders = cut.FindAll("input.form-range");
        Assert.Equal("500", sliders[0].GetAttribute("value"));
        Assert.Equal("350", sliders[1].GetAttribute("value"));
    }
}
