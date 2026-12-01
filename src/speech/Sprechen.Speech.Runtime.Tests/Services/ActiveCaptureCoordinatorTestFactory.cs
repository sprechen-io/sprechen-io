using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Sprechen.Speech.Runtime.Tests.Services;

/// <summary>
/// Erzeugt den Aufnahmekoordinator mit echtem Segmentierer und lokalem Audiopuffer
/// für Tests des Aufnahmeablaufs.
/// </summary>
internal static class ActiveCaptureCoordinatorTestFactory
{
    internal static SpeechCaptureActiveCaptureCoordinator Create(
        IBrowserDebugConsole browserDebugConsole,
        ICaptureDiagnosticsReporter reporter,
        IMicGateState micGateState)
    {
        var segmenterFactory = CreateSegmenterFactory(
            new SpeechCaptureClientOptions(),
            new PcmSpeechCaptureSegmenterOptions
            {
                SpeechStartConfirmation = TimeSpan.FromMilliseconds(40),
                TailSilence = TimeSpan.FromMilliseconds(20),
                MaxInitialSilence = TimeSpan.FromSeconds(10),
            });

        return Create(
            new Mock<IUserSpeechBargeInHandler>(MockBehavior.Strict).Object,
            new ActiveCaptureTrace(
                browserDebugConsole,
                NullLogger<SpeechCaptureActiveCaptureCoordinator>.Instance,
                reporter),
            segmenterFactory,
            new InMemorySpeechSampleRing(maxLookbackMs: 5_000),
            micGateState);
    }

    internal static SpeechCaptureActiveCaptureCoordinator Create(
        IUserSpeechBargeInHandler bargeInHandler,
        IBrowserDebugConsole browserDebugConsole,
        SpeechCaptureSegmenterFactory segmenterFactory,
        SpeechSampleRing sampleRing,
        IMicGateState micGateState,
        SpeechCaptureSpeechAmplitudeThresholdResolver? speechAmplitudeThresholdResolver = null,
        IOptions<SpeechCaptureClientOptions>? captureOptions = null)
        => Create(
            bargeInHandler,
            new ActiveCaptureTrace(browserDebugConsole, NullLogger<SpeechCaptureActiveCaptureCoordinator>.Instance),
            segmenterFactory,
            sampleRing,
            micGateState,
            speechAmplitudeThresholdResolver,
            captureOptions);

    internal static SpeechCaptureActiveCaptureCoordinator Create(
        IUserSpeechBargeInHandler bargeInHandler,
        ActiveCaptureTrace trace,
        SpeechCaptureSegmenterFactory segmenterFactory,
        SpeechSampleRing sampleRing,
        IMicGateState micGateState,
        SpeechCaptureSpeechAmplitudeThresholdResolver? speechAmplitudeThresholdResolver = null,
        IOptions<SpeechCaptureClientOptions>? captureOptions = null)
        => new(
            new ActiveCaptureRuntimeGraph(bargeInHandler, trace, segmenterFactory, sampleRing, micGateState, captureOptions),
            speechAmplitudeThresholdResolver);

    internal static SpeechCaptureSegmenterFactory CreateSegmenterFactory(
        SpeechCaptureClientOptions captureOptions,
        PcmSpeechCaptureSegmenterOptions segmenterOptions)
        => new(new SpeechCaptureSegmenterOptionsFactory(
            Options.Create(captureOptions),
            Options.Create(segmenterOptions)));
}
