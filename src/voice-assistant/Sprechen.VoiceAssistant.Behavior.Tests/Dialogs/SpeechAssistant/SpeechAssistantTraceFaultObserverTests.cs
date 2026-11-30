using Microsoft.Extensions.Logging;
using System.Threading.Tasks.Sources;
using Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;
using Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;
using Xunit;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft die Beobachtung von Trace-ValueTasks: Fehler werden auf Debug protokolliert, Erfolge und Abbrüche ohne Logeintrag behandelt.
/// </summary>
public sealed class SpeechAssistantTraceFaultObserverTests
{
    [Fact]
    public void Observe_synchronously_completed_trace_does_not_log_or_schedule()
    {
        var logger = new RecordingLogger<ISpeechAssistantService>();

        SpeechAssistantTraceFaultObserver.Observe(ValueTask.CompletedTask, logger);

        Assert.Empty(logger.Entries);
    }

    [Fact]
    public void Observe_pending_trace_consumes_successful_completion_without_logging()
    {
        var logger = new RecordingLogger<ISpeechAssistantService>();
        var pending = new PendingTrace();

        SpeechAssistantTraceFaultObserver.Observe(pending.Operation, logger);
        Assert.False(pending.ResultConsumed);

        pending.Complete();

        Assert.True(pending.ResultConsumed);
        Assert.Empty(logger.Entries);
    }

    [Fact]
    public void Observe_faulted_trace_logs_the_fault_at_debug_without_throwing()
    {
        var logger = new RecordingLogger<ISpeechAssistantService>();
        var faulted = ValueTask.FromException(new InvalidOperationException("trace boom"));

        SpeechAssistantTraceFaultObserver.Observe(faulted, logger);

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Debug, entry.Level);
        Assert.IsType<InvalidOperationException>(entry.Exception);
    }

    [Fact]
    public void Observe_canceled_trace_is_swallowed_without_logging()
    {
        var logger = new RecordingLogger<ISpeechAssistantService>();
        var canceled = ValueTask.FromException(new OperationCanceledException());

        SpeechAssistantTraceFaultObserver.Observe(canceled, logger);

        Assert.Empty(logger.Entries);
    }

    private sealed class PendingTrace : IValueTaskSource
    {
        private ManualResetValueTaskSourceCore<bool> _source = new() { RunContinuationsAsynchronously = false };

        public ValueTask Operation => new(this, _source.Version);

        public bool ResultConsumed { get; private set; }

        public void Complete() => _source.SetResult(true);

        public ValueTaskSourceStatus GetStatus(short token) => _source.GetStatus(token);

        public void OnCompleted(Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags)
            => _source.OnCompleted(continuation, state, token, flags);

        public void GetResult(short token)
        {
            _source.GetResult(token);
            ResultConsumed = true;
        }
    }
}
