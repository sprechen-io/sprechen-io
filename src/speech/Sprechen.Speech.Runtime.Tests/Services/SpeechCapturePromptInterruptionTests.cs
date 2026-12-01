namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(SpeechCaptureModeBehaviorTests))]
public sealed class SpeechCapturePromptInterruptionTests
{
    [Fact]
    public void For_PromptInterruption_EnablesBargeIn()
    {
        var behavior = SpeechCaptureModeBehavior.For(SpeechCaptureMode.PromptInterruption);

        Assert.True(behavior.BargeInEnabled);
        Assert.True(behavior.RequiresActivePlaybackContext);
        Assert.False(behavior.UsesActivationProfile);
        Assert.False(behavior.IsContinuationMode);
    }

    [Fact]
    public void For_PromptInterruptionDetection_RequiresPlaybackContextWithoutBargeIn()
    {
        var behavior = SpeechCaptureModeBehavior.For(SpeechCaptureMode.PromptInterruptionDetection);

        Assert.False(behavior.BargeInEnabled);
        Assert.True(behavior.RequiresActivePlaybackContext);
        Assert.False(behavior.UsesActivationProfile);
        Assert.False(behavior.IsContinuationMode);
    }

    [Fact]
    public void For_PromptInterruption_HasDistinctOnsetDescription()
    {
        var promptInterruption = SpeechCaptureModeBehavior.For(SpeechCaptureMode.PromptInterruption);
        var detection = SpeechCaptureModeBehavior.For(SpeechCaptureMode.PromptInterruptionDetection);
        var listening = SpeechCaptureModeBehavior.For(SpeechCaptureMode.Listening);

        Assert.NotEqual(promptInterruption.SpeechOnsetDescription, detection.SpeechOnsetDescription);
        Assert.NotEqual(promptInterruption.SpeechOnsetDescription, listening.SpeechOnsetDescription);
        Assert.NotEqual(detection.SpeechOnsetDescription, listening.SpeechOnsetDescription);
    }

    [Fact]
    public void For_OnlyPromptInterruption_EnablesBargeIn()
    {
        var allModes = Enum.GetValues<SpeechCaptureMode>();
        var modesWithBargeIn = allModes
            .Select(SpeechCaptureModeBehavior.For)
            .Where(b => b.BargeInEnabled)
            .Select(b => b.Mode)
            .ToArray();

        Assert.Equal([SpeechCaptureMode.PromptInterruption], modesWithBargeIn);
    }
}
