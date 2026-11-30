using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Sprechen.Speech.App.Contracts.Messages;

namespace Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

internal sealed class ClientMessageBusSpeechInteractionSignals(ClientMessageBus messageBus) : ISpeechInteractionSignals
{
    private readonly ConcurrentQueue<SpeechCaptureFailed> _failures = new();
    private readonly ConcurrentBag<Func<SpeechCaptureFailed, ValueTask>> _failureHandlers = new();
    private bool _isRecording;
    private EarconFamily? _activeFamily;
    private SpeechAssistantActivationState _activationState = SpeechAssistantActivationState.NotStarted;
    private SpeechWakeListeningFallbackState _wakeListeningFallbackState = SpeechWakeListeningFallbackState.Inactive;

    SpeechAssistantActivationState ISpeechCaptureFeedback.ActivationState => _activationState;

    bool ISpeechCaptureRecordingIndicator.IsRecording => _isRecording;

    SpeechWakeListeningFallbackState ISpeechWakeListeningFallbackSignals.WakeListeningFallbackState => _wakeListeningFallbackState;

    EarconFamily? IEarconFamilySignals.ActiveFamily => _activeFamily;

    public IReadOnlyCollection<SpeechCaptureFailed> Failures => _failures.ToArray();

    ValueTask ISpeechCaptureFeedback.SetActivationStateAsync(SpeechAssistantActivationState activationState)
    {
        _activationState = activationState;
        return ValueTask.CompletedTask;
    }

    public ValueTask ReportFailureAsync(string message)
    {
        return ReportFailureAsync(SpeechErrorCode.Unspecified, message);
    }

    public async ValueTask ReportFailureAsync(SpeechErrorCode errorCode, string message)
    {
        var failure = new SpeechCaptureFailed(errorCode, message);
        _failures.Enqueue(failure);
        messageBus.Logger.LogWarning("Speech capture failure {ErrorCode}: {Message}", errorCode, message);
        foreach (var handler in _failureHandlers)
        {
            await handler(failure).ConfigureAwait(false);
        }
    }

    IDisposable ISpeechCaptureFeedback.SubscribeToActivationStateChanged(Func<SpeechAssistantActivationStateChanged, ValueTask> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return NullScope.Instance;
    }

    public IDisposable SubscribeToFailures(Func<SpeechCaptureFailed, ValueTask> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        _failureHandlers.Add(handler);
        return NullScope.Instance;
    }

    ValueTask<IAsyncDisposable> ISpeechCaptureRecordingIndicator.BeginRecordingAsync()
    {
        _isRecording = true;
        return ValueTask.FromResult<IAsyncDisposable>(new RecordingSpeechInteractionScope(this));
    }

    ValueTask ISpeechCaptureRecordingIndicator.EnsureStoppedAsync()
    {
        StopRecording();
        return ValueTask.CompletedTask;
    }

    IDisposable ISpeechCaptureRecordingIndicator.SubscribeToRecordingStateChanged(Func<SpeechAssistantRecordingStateChanged, ValueTask> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return NullScope.Instance;
    }

    ValueTask ISpeechBargeInSignals.PublishBargeInAsync()
    {
        return ValueTask.CompletedTask;
    }

    IDisposable ISpeechBargeInSignals.SubscribeToBargeIn(Func<ValueTask> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return NullScope.Instance;
    }

    ValueTask IEarconFamilySignals.SetActiveFamilyAsync(EarconFamily? activeFamily)
    {
        _activeFamily = activeFamily;
        return ValueTask.CompletedTask;
    }

    IDisposable IEarconFamilySignals.SubscribeToActiveFamilyChanged(Func<EarconFamilyChanged, ValueTask> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return NullScope.Instance;
    }

    ValueTask ISpeechWakeListeningFallbackSignals.SetWakeListeningFallbackStateAsync(SpeechWakeListeningFallbackState state)
    {
        _wakeListeningFallbackState = state;
        return ValueTask.CompletedTask;
    }

    IDisposable ISpeechWakeListeningFallbackSignals.SubscribeToWakeListeningFallbackStateChanged(
        Func<SpeechWakeListeningFallbackStateChanged, ValueTask> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return NullScope.Instance;
    }

    ValueTask ISpeechCaptureStoppedSignals.PublishStoppedAsync(string languageCode, string? finalTranscript)
    {
        return ValueTask.CompletedTask;
    }

    IDisposable ISpeechCaptureStoppedSignals.SubscribeToStopped(Func<SpeechCaptureStopped, ValueTask> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return NullScope.Instance;
    }

    internal void StopRecording()
    {
        _isRecording = false;
    }
}
