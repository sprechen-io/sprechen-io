using Moq;

namespace Sprechen.Voice.App.Tests.Components;

internal static class SpeechCaptureSettingsTabFixture
{
    public static void ConfigureSilenceSliderBounds(Mock<ISpeechCaptureSilenceDebounceSettings> silence)
    {
        silence.SetupGet(owner => owner.SilenceDebounceMsMin).Returns(500);
        silence.SetupGet(owner => owner.SilenceDebounceMsMax).Returns(6000);
        silence.SetupGet(owner => owner.SilenceDebounceMsStep).Returns(100);
        silence.SetupGet(owner => owner.SilenceDebounceMsMid).Returns(3000);
    }
}
