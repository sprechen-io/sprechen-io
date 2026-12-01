using static Sprechen.Speech.Runtime.Tests.Capture.PcmSpeechCaptureStartContextPolicyTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Capture;

[Collection(nameof(PcmSpeechCaptureStartContextPolicyTests))]
public sealed class PcmSpeechCaptureRecentPlaybackGuardTests
{
    [Fact]
    public void RecentlySettledIdleGuard_WidensToCoverLargeOutputLatencyTail()
    {
        // Die gemeldeten 300 ms Ausgangslatenz plus 30 ms Reserve übersteigen die Grundfrist von 160 ms.
        var policy = CreatePolicy(SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle, outputLatencyMs: 300);
        Assert.Equal(330, policy.RecentPlaybackSpeechStartGuardMs);
    }

    [Fact]
    public void RecentlySettledContinuationGuard_WidensToCoverLargeOutputLatencyTail()
    {
        var policy = CreatePolicy(SpeechCaptureStartContext.AssistantPlaybackRecentlySettledContinuation, outputLatencyMs: 300);
        Assert.Equal(330, policy.RecentPlaybackSpeechStartGuardMs);
    }

    [Fact]
    public void RecentPlaybackGuard_LeavesGuardUnchangedForSmallInteractiveLatency()
    {
        // 20 ms Latenz plus Reserve liegen unter 160 ms; die konfigurierte Grundfrist darf nicht verkürzt werden.
        var idle = CreatePolicy(SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle, outputLatencyMs: 20);
        var continuation = CreatePolicy(SpeechCaptureStartContext.AssistantPlaybackRecentlySettledContinuation, outputLatencyMs: 20);

        Assert.Equal(160, idle.RecentPlaybackSpeechStartGuardMs);
        Assert.Equal(160, continuation.RecentPlaybackSpeechStartGuardMs);
    }

    [Fact]
    public void RelaxedShortConfirmationGuard_GrowsOnlyModestlyAtInteractiveLatency()
    {
        // Die Grundfrist von 60 ms für Kurzbestätigungen wächst bei 40 ms Latenz auf 70 ms,
        // bei 300 ms Latenz auf 330 ms. Geprüft wird die Frist, keine tatsächliche Spracherkennung.
        var interactive = new PcmSpeechCaptureStartContextPolicy(
            SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle,
            RelaxedShortConfirmationOptions(),
            recentPlaybackOutputLatencyMs: 40);
        var playback = new PcmSpeechCaptureStartContextPolicy(
            SpeechCaptureStartContext.AssistantPlaybackRecentlySettledIdle,
            RelaxedShortConfirmationOptions(),
            recentPlaybackOutputLatencyMs: 300);

        Assert.Equal(70, interactive.RecentPlaybackSpeechStartGuardMs);
        Assert.Equal(330, playback.RecentPlaybackSpeechStartGuardMs);
    }

    [Fact]
    public void OutputLatency_DoesNotOpenGuardForNonRecentPlaybackContexts()
    {
        // Ohne kürzlich beendete Wiedergabe bleibt diese Schutzfrist auch bei hoher Latenz unbenutzt.
        var clean = CreatePolicy(SpeechCaptureStartContext.CleanListening, outputLatencyMs: 500);
        var active = CreatePolicy(SpeechCaptureStartContext.AssistantPlaybackActive, outputLatencyMs: 500);

        Assert.Equal(0, clean.RecentPlaybackSpeechStartGuardMs);
        Assert.Equal(0, active.RecentPlaybackSpeechStartGuardMs);
    }

    private static PcmSpeechCaptureSegmenterOptions RelaxedShortConfirmationOptions()
    {
        return new PcmSpeechCaptureSegmenterOptions
        {
            RecentPlaybackSpeechStartGuard = TimeSpan.FromMilliseconds(60),
            OutputLatencyGuardMargin = TimeSpan.FromMilliseconds(30),
        };
    }
}
