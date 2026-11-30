using static Sprechen.Speech.Runtime.Tests.Capture.PcmSpeechCaptureStartContextPolicyTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Capture;

[Collection(nameof(PcmSpeechCaptureStartContextPolicyTests))]
public sealed class PcmSpeechCaptureStartContextPolicyTests
{
    [Fact]
    public void CleanListening_DisablesPlaybackCalibrationAndLeakageGuard()
    {
        var policy = CreatePolicy(SpeechCaptureStartContext.CleanListening);

        Assert.False(policy.UsesPlaybackLeakageStartGuard);
        Assert.False(policy.UsesAdaptiveSpeechFloor());
        Assert.False(policy.AcceptsStartupCalibrationSample(averageAmplitude: 0));
        Assert.Equal(0, policy.RecentPlaybackSpeechStartGuardMs);
        Assert.Equal(0, policy.GetCalibrationChunkCount());
        Assert.False(policy.ShouldDropBufferedPreRollOnSpeechStart());
        // Ohne eigene Wiedergabe wird keine adaptive Obergrenze benötigt; die Begrenzung bleibt wirkungslos.
        Assert.Null(policy.ResolveIdleAdaptiveFloorCeiling());
    }

    [Fact]
    public void AssistantPlaybackActive_UsesActiveCalibrationAndDropsPreRoll()
    {
        var policy = CreatePolicy(SpeechCaptureStartContext.AssistantPlaybackActive);

        Assert.True(policy.UsesPlaybackLeakageStartGuard);
        Assert.True(policy.UsesAdaptiveSpeechFloor());
        Assert.True(policy.AcceptsStartupCalibrationSample(averageAmplitude: 2000));
        Assert.Equal(8, policy.GetCalibrationChunkCount());
        Assert.Equal(220, policy.ResolveSpeechStartAdaptiveMargin());
        Assert.True(policy.ShouldDropBufferedPreRollOnSpeechStart());
        Assert.Equal(0, policy.RecentPlaybackSpeechStartGuardMs);
        // Während eigener Wiedergabe darf die Leerlaufbegrenzung den gesonderten Abstand von 220 nicht verändern.
        Assert.Null(policy.ResolveIdleAdaptiveFloorCeiling());
    }

    [Fact]
    public void RecentlySettledIdle_UsesRecentPlaybackGuardAndLowAmplitudeCalibration()
    {
        var policy = CreatePolicy(SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle);

        Assert.True(policy.UsesPlaybackLeakageStartGuard);
        Assert.True(policy.UsesAdaptiveSpeechFloor());
        Assert.True(policy.AcceptsStartupCalibrationSample(averageAmplitude: 999));
        Assert.False(policy.AcceptsStartupCalibrationSample(averageAmplitude: 1000));
        Assert.Equal(2, policy.GetCalibrationChunkCount());
        Assert.Equal(120, policy.ResolveSpeechStartAdaptiveMargin());
        Assert.Equal(160, policy.RecentPlaybackSpeechStartGuardMs);
        Assert.False(policy.ShouldDropBufferedPreRollOnSpeechStart());
        // Nur der Leerlauf nach Wiedergabe begrenzt die adaptive Schwelle.
        // Die Obergrenze 350 + 300 bleibt über der statischen Mindestschwelle.
        Assert.Equal(650, policy.ResolveIdleAdaptiveFloorCeiling());
        Assert.True(policy.ResolveIdleAdaptiveFloorCeiling() > 350);
    }

    [Fact]
    public void RecentlySettledContinuation_UsesRecentPlaybackGuardWithoutCalibration()
    {
        var policy = CreatePolicy(SpeechCaptureStartContext.AssistantPlaybackRecentlySettledContinuation);

        Assert.True(policy.UsesPlaybackLeakageStartGuard);
        Assert.False(policy.UsesAdaptiveSpeechFloor());
        Assert.False(policy.AcceptsStartupCalibrationSample(averageAmplitude: 0));
        Assert.Equal(0, policy.GetCalibrationChunkCount());
        Assert.Equal(160, policy.RecentPlaybackSpeechStartGuardMs);
        Assert.False(policy.ShouldDropBufferedPreRollOnSpeechStart());
        // Bei der Fortsetzung nach abgeklungener Wiedergabe ist keine adaptive Begrenzung vorgesehen.
        Assert.Null(policy.ResolveIdleAdaptiveFloorCeiling());
    }

    [Fact]
    public void IsBelowPlaybackLeakageBypassThreshold_UsesConfiguredExclusiveThreshold()
    {
        var policy = CreatePolicy(SpeechCaptureStartContext.AssistantPlaybackActive);

        Assert.True(policy.IsBelowPlaybackLeakageBypassThreshold(999));
        Assert.False(policy.IsBelowPlaybackLeakageBypassThreshold(1000));
    }

    [Fact]
    public void IdleAdaptiveFloorCeiling_WithZeroMargin_NeverDropsBelowStaticThreshold()
    {
        // Auch bei Abstand null darf die adaptive Obergrenze nicht unter die statische Sprachbeginnschwelle fallen.
        var options = new PcmSpeechCaptureSegmenterOptions
        {
            SpeechAmplitudeThreshold = 350,
            IdleAdaptiveFloorMaxMargin = 0,
        };
        var policy = new PcmSpeechCaptureStartContextPolicy(
            SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle,
            options);

        Assert.Equal(350, policy.ResolveIdleAdaptiveFloorCeiling());
    }
}

internal static class PcmSpeechCaptureStartContextPolicyTestSetup
{
    internal static PcmSpeechCaptureStartContextPolicy CreatePolicy(
        SpeechCaptureStartContext context,
        double outputLatencyMs = 0)
    {
        return new PcmSpeechCaptureStartContextPolicy(
            context,
            new PcmSpeechCaptureSegmenterOptions
            {
                ActivePlaybackCalibrationChunkCount = 8,
                RecentPlaybackCalibrationChunkCount = 2,
                PlaybackLeakageBypassAmplitudeThreshold = 1000,
                SpeechStartAdaptiveMargin = 120,
                ActivePlaybackSpeechStartAdaptiveMargin = 220,
                RecentPlaybackSpeechStartGuard = TimeSpan.FromMilliseconds(160),
                OutputLatencyGuardMargin = TimeSpan.FromMilliseconds(30),
            },
            outputLatencyMs);
    }
}
