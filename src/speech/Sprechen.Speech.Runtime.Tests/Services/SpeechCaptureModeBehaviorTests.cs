namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(SpeechCaptureModeBehaviorTests))]
public sealed class SpeechCaptureModeBehaviorTests
{
    [Theory]
    [InlineData(SpeechCaptureMode.Listening)]
    [InlineData(SpeechCaptureMode.ListeningContinuation)]
    [InlineData(SpeechCaptureMode.ActivationListening)]
    [InlineData(SpeechCaptureMode.ActivationListeningContinuation)]
    [InlineData(SpeechCaptureMode.ShortConfirmation)]
    [InlineData(SpeechCaptureMode.PromptInterruption)]
    [InlineData(SpeechCaptureMode.PromptInterruptionDetection)]
    public void For_ValidMode_ReturnsBehaviorWithMatchingMode(SpeechCaptureMode mode)
    {
        var behavior = SpeechCaptureModeBehavior.For(mode);

        Assert.Equal(mode, behavior.Mode);
        Assert.NotNull(behavior.SpeechOnsetDescription);
        Assert.NotEmpty(behavior.SpeechOnsetDescription);
    }

    [Fact]
    public void For_UnknownMode_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SpeechCaptureModeBehavior.For((SpeechCaptureMode)999));
    }

    [Theory]
    [InlineData(SpeechCaptureMode.ActivationListening, false)]
    [InlineData(SpeechCaptureMode.ActivationListeningContinuation, true)]
    public void For_ActivationModes_UsesActivationProfile(
        SpeechCaptureMode mode,
        bool expectedContinuation)
    {
        var behavior = SpeechCaptureModeBehavior.For(mode);

        Assert.True(behavior.UsesActivationProfile);
        Assert.False(behavior.BargeInEnabled);
        Assert.False(behavior.RequiresActivePlaybackContext);
        Assert.Equal(expectedContinuation, behavior.IsContinuationMode);
    }

    [Theory]
    [InlineData(SpeechCaptureMode.Listening, false)]
    [InlineData(SpeechCaptureMode.ListeningContinuation, true)]
    public void For_StandardListeningModes_HasNoSpecialFlags(SpeechCaptureMode mode, bool expectedContinuation)
    {
        var behavior = SpeechCaptureModeBehavior.For(mode);

        Assert.False(behavior.BargeInEnabled);
        Assert.False(behavior.UsesActivationProfile);
        Assert.False(behavior.RequiresActivePlaybackContext);
        Assert.Equal(expectedContinuation, behavior.IsContinuationMode);
    }

    [Fact]
    public void TheLongerOnsetWindow_IsCarriedByTheModeledProfile_NotByABehaviorFlag()
    {
        // Die unterschiedlichen Stillegrenzen müssen aus den modellierten Profilen hervorgehen.
        var debounceByMode = Enum.GetValues<SpeechCaptureMode>()
            .ToDictionary(mode => mode, SpeechCaptureProfileCatalogReader.GetSilenceDebounceMs);

        var longest = debounceByMode.Values.Max();

        var modesWithTheLongestWindow = debounceByMode
            .Where(entry => entry.Value == longest)
            .Select(entry => entry.Key)
            .ToArray();

        Assert.Equal([SpeechCaptureMode.ActivationListening], modesWithTheLongestWindow);
        Assert.All(debounceByMode.Values, debounce => Assert.True(debounce.GetValueOrDefault() > 0));
    }

    [Fact]
    public void For_ShortConfirmation_UsesShortConfirmationProfileWithoutOtherFlags()
    {
        var behavior = SpeechCaptureModeBehavior.For(SpeechCaptureMode.ShortConfirmation);

        Assert.True(behavior.UsesShortConfirmationProfile);
        Assert.False(behavior.BargeInEnabled);
        Assert.False(behavior.UsesActivationProfile);
        Assert.False(behavior.RequiresActivePlaybackContext);
        Assert.False(behavior.IsContinuationMode);
    }

    [Fact]
    public void For_ShortConfirmationProfile_IsRestrictedToShortConfirmationMode()
    {
        var modesWithShortConfirmation = Enum.GetValues<SpeechCaptureMode>()
            .Select(SpeechCaptureModeBehavior.For)
            .Where(behavior => behavior.UsesShortConfirmationProfile)
            .Select(behavior => behavior.Mode)
            .ToArray();

        Assert.Equal([SpeechCaptureMode.ShortConfirmation], modesWithShortConfirmation);
    }

    [Fact]
    public void Default_HasListeningMode()
    {
        var defaultBehavior = default(SpeechCaptureModeBehavior);

        Assert.Equal(SpeechCaptureMode.Listening, defaultBehavior.Mode);
        Assert.False(defaultBehavior.BargeInEnabled);
        Assert.Null(defaultBehavior.SpeechOnsetDescription);
    }
}
