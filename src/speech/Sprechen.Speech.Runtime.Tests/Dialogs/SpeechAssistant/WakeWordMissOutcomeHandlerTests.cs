using Moq;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using Sprechen.Speech.WakeWord.Contracts;

using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.WakeWordMissTestFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(WakeWordMissOutcomeHandlerTestCollection))]
public sealed class WakeWordMissGuidanceTests
{
    private static WakeArbitrationOutcomeMiss StitchStartedMiss()
        => new(
            new WakeWordActivationEvaluation(WakeWordActivationStatus.MissingLeadingWakeWord, "okay", string.Empty, ConfidencePercent: 40),
            stitchStartedTranscriptText: "okay");

    [Fact]
    public async Task HandleAsync_OnNthConsecutiveMiss_SpeaksGuidanceInsteadOfEarcon()
    {
        var (handler, context, earcon, tts) = CreateHandlerWithRecordingPlayback(Guidance(missThreshold: 2));

        await HandlePlainMissesAsync(handler, context, count: 2);

        // Bei Schwelle 2 folgt auf den ersten Fehlschlag ein Ton, auf den zweiten die gesprochene Hilfe ohne weiteren Ton.
        Assert.Single(earcon.PlayedEarcons);
        var spoken = Assert.Single(tts.Calls);
        Assert.Equal(PrimaryHint, spoken.Text);
        Assert.Equal("de", spoken.LanguageCode);
    }

    [Fact]
    public async Task HandleAsync_SecondGuidance_SpeaksTheVaryingAlternativesHelp_NotAVerbatimRepeat()
    {
        // Wartezeit und Obergrenze null erlauben erneute Hilfe ohne Uhrfortschritt;
        // Schwelle 1 macht den nächsten echten Fehlschlag unmittelbar beobachtbar.
        var (handler, context, earcon, tts) = CreateHandlerWithRecordingPlayback(
            Guidance(missThreshold: 1, cooldownSeconds: 0, maxCooldownSeconds: 0));

        await HandlePlainMissesAsync(handler, context, count: 2);

        var calls = tts.Calls.ToList();
        Assert.Equal(2, calls.Count);
        Assert.Equal(PrimaryHint, calls[0].Text);
        Assert.Equal(AlternativesHint, calls[1].Text);
        Assert.NotEqual(calls[0].Text, calls[1].Text);
        Assert.Empty(earcon.PlayedEarcons);
    }

    [Fact]
    public async Task HandleAsync_BelowThreshold_PlaysEarconAndNeverSpeaks()
    {
        var (handler, context, earcon, tts) = CreateHandlerWithRecordingPlayback(Guidance(missThreshold: 3));

        await HandlePlainMissesAsync(handler, context, count: 2);

        Assert.Equal(2, earcon.PlayedEarcons.Count);
        Assert.Empty(tts.Calls);
    }

    [Fact]
    public async Task HandleAsync_StitchStartedMiss_DoesNotCountTowardStreak()
    {
        var (handler, context, earcon, tts) = CreateHandlerWithRecordingPlayback(Guidance(missThreshold: 2));

        // Ein zur Zusammenführung gespeicherter Anfang darf weder Ton noch Zählerfortschritt
        // auslösen. Erst zwei folgende echte Fehlschläge erreichen hier die Hilfeschwelle.
        await HandleMissAsync(handler, context, StitchStartedMiss());
        await HandleMissAsync(handler, context, PlainMiss());

        Assert.Empty(tts.Calls);
        Assert.Single(earcon.PlayedEarcons);

        await HandleMissAsync(handler, context, PlainMiss());
        Assert.Single(tts.Calls);
    }

    [Fact]
    public async Task HandleAsync_AfterFirstWake_NeverSpeaksGuidance()
    {
        var earcon = new RecordingEarconPlayer();
        var tts = new RecordingTextToSpeechPlayer();
        var (handler, context, gate) = CreateHandler(earcon, tts, Guidance(missThreshold: 2));

        gate.RecordWake();

        await HandlePlainMissesAsync(handler, context, count: 4);

        Assert.Empty(tts.Calls);
        Assert.Equal(4, earcon.PlayedEarcons.Count);
    }
}

[Collection(nameof(WakeWordMissOutcomeHandlerTestCollection))]
public sealed class WakeWordMissEarconFallbackTests
{
    [Fact]
    public async Task HandleAsync_WhenGuidancePlaybackFails_DegradesToEarcon()
    {
        var earcon = new RecordingEarconPlayer();
        var tts = new ThrowingTextToSpeechPlayer();
        var (handler, context, _) = CreateHandler(earcon, tts, Guidance(missThreshold: 1));

        await HandleMissAsync(handler, context, PlainMiss());

        Assert.Equal(1, tts.AttemptCount);
        Assert.Single(earcon.PlayedEarcons);
    }

    [Fact]
    public async Task HandleAsync_WhenNoGuidanceModeled_AlwaysPlaysEarcon()
    {
        var (handler, context, earcon, tts) = CreateHandlerWithRecordingPlayback(recoveryGuidance: null);

        await HandlePlainMissesAsync(handler, context, count: 3);

        Assert.Empty(tts.Calls);
        Assert.Equal(3, earcon.PlayedEarcons.Count);
    }
}

internal static class WakeWordMissTestFixture
{
    private const string CorrelationId = "corr-miss-1";

    internal const string PrimaryHint = "Um zu starten, sagen Sie: Okay Alex.";

    internal const string AlternativesHint = "Um zu starten, sagen Sie: Okay Alex. Sie können auch Hey Alex oder Ok Alex sagen.";

    internal static WakeRecoveryGuidance Guidance(int missThreshold, int cooldownSeconds = 60, int maxCooldownSeconds = 300)
        => new(PrimaryHint, AlternativesHint, "de", missThreshold, TimeSpan.FromSeconds(cooldownSeconds), TimeSpan.FromSeconds(maxCooldownSeconds));

    private static WakeWordInventory Inventory()
        => new(["Okay"], [], EarconId.WakeWordNotRecognized);

    internal static WakeArbitrationOutcomeMiss PlainMiss()
        => new(
            new WakeWordActivationEvaluation(WakeWordActivationStatus.MissingLeadingWakeWord, "noise", string.Empty, ConfidencePercent: 30),
            stitchStartedTranscriptText: null);

    internal static ValueTask<bool> HandleMissAsync(
        WakeWordMissOutcomeHandler handler,
        WakeRuntimeContext context,
        WakeArbitrationOutcomeMiss miss)
        => handler.HandleAsync(
            context,
            OutcomeSink(),
            Mock.Of<IWakeWordTelemetrySink>(),
            CorrelationId,
            Inventory(),
            miss,
            CancellationToken.None);

    internal static async Task HandlePlainMissesAsync(
        WakeWordMissOutcomeHandler handler,
        WakeRuntimeContext context,
        int count)
    {
        for (var i = 0; i < count; i++)
        {
            await HandleMissAsync(handler, context, PlainMiss());
        }
    }

    internal static (
        WakeWordMissOutcomeHandler Handler,
        WakeRuntimeContext Context,
        RecordingEarconPlayer Earcon,
        RecordingTextToSpeechPlayer TextToSpeech) CreateHandlerWithRecordingPlayback(WakeRecoveryGuidance? recoveryGuidance)
    {
        var earcon = new RecordingEarconPlayer();
        var tts = new RecordingTextToSpeechPlayer();
        var (handler, context, _) = CreateHandler(earcon, tts, recoveryGuidance);
        return (handler, context, earcon, tts);
    }

    internal static (WakeWordMissOutcomeHandler Handler, WakeRuntimeContext Context, WakeRecoveryGuidanceGate Gate) CreateHandler(
        IEarconPlayer earcon,
        ITextToSpeechPlayer tts,
        WakeRecoveryGuidance? recoveryGuidance)
    {
        var gate = new WakeRecoveryGuidanceGate(new MutableClock(DateTimeOffset.UnixEpoch));
        var handler = new WakeWordMissOutcomeHandler(gate);
        var context = CreateContext(earcon, tts, recoveryGuidance);
        return (handler, context, gate);
    }

    private static WakeRuntimeContext CreateContext(
        IEarconPlayer earcon,
        ITextToSpeechPlayer tts,
        WakeRecoveryGuidance? recoveryGuidance)
    {
        var detection = new WakeWordDetectionDependencies(
            Mock.Of<IWakeWordProvider>(),
            Mock.Of<IAcousticWakeWordDetectorConfigurationResolver>(),
            Mock.Of<IAcousticWakeWordScorer>(),
            Mock.Of<IAcousticWakeWordTriggerPolicy>());
        var capture = new WakeRuntimeCaptureDependencies(
            new SpeechRecognitionWorker(Mock.Of<ISpeechRecognitionClient>()),
            Mock.Of<IContinuousSegmentStreamSource>());
        var feedback = new WakeRuntimeFeedbackDependencies(
            Mock.Of<ISpeechInteractionSignals>(),
            playback: new(earcon, tts),
            guidance: new(
                recoveryGuidance,
                new MicrophoneAvailabilityGuidance(
                    text: new(
                        "device unavailable",
                        "permission denied",
                        "microphone unavailable",
                        "microphone recovered",
                        "de"),
                    escalation: new(UnavailableThreshold: 3, Cooldown: TimeSpan.Zero, MaxCooldown: TimeSpan.Zero))),
            diagnostics: new(Mock.Of<IWakeWordTelemetrySink>()));
        return new WakeRuntimeContext(detection, capture, feedback);
    }

    private static IWakeRuntimeOutcomeSink OutcomeSink()
    {
        var sink = new Mock<IWakeRuntimeOutcomeSink>();
        sink.Setup(s => s.PublishAsync(It.IsAny<WakeRuntimeOutcome>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        return sink.Object;
    }
}

/// <summary>
/// Prüft Wiederherstellungshinweise vor der ersten Aktivierung, Ersatz durch Hinweistöne
/// und die Fehlerzählung. Ein zur Zusammenführung bewahrter Anfang erzeugt weder Ton
/// noch Hilfe und erhöht den Zähler nicht. Ohne fällige oder verfügbare Hilfe sowie
/// nach fehlgeschlagener Hilfeausgabe wird der Hinweiston verwendet.
/// </summary>
[CollectionDefinition(nameof(WakeWordMissOutcomeHandlerTestCollection))]
public sealed class WakeWordMissOutcomeHandlerTestCollection;
