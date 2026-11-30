namespace Sprechen.Speech.Runtime.Tests.Services;

internal static class WakeWordTelemetryForwardingSinkTestSetup
{
    internal const string CorrelationId = "abc123";

    internal static (WakeWordTelemetryForwardingSink Sink, RecordingSpeechAssistantTrace Trace, RecordingLogger<WakeWordTelemetryForwardingSink> Logger) CreateSink()
    {
        var trace = new RecordingSpeechAssistantTrace();
        var logger = new RecordingLogger<WakeWordTelemetryForwardingSink>();
        var sink = new WakeWordTelemetryForwardingSink(trace, logger);
        return (sink, trace, logger);
    }
}
