namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

internal sealed class GatedEvaluationTelemetryLease(bool failRelease) : IEvaluationTelemetryExclusiveLease
{
    private readonly ExclusiveEvaluationTelemetryLease _lease = new();
    private readonly TaskCompletionSource _releaseStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _finishRelease = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly bool _failRelease = failRelease;
    private int _acquisitionAttempts;

    internal Task ReleaseStarted => _releaseStarted.Task;

    internal int AcquisitionCount => _lease.AcquisitionCount;

    internal int AcquisitionAttempts => Volatile.Read(ref _acquisitionAttempts);

    internal int HeldCount => _lease.HeldCount;

    internal void FinishRelease() => _finishRelease.TrySetResult();

    public async ValueTask<IEvaluationTelemetryExclusiveLeaseHandle?> TryAcquireAsync(
        string leaseKey,
        CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _acquisitionAttempts);
        var handle = await _lease.TryAcquireAsync(leaseKey, cancellationToken);
        return handle is null ? null : new GatedHandle(this, handle);
    }

    private sealed class GatedHandle(
        GatedEvaluationTelemetryLease lease,
        IEvaluationTelemetryExclusiveLeaseHandle handle) : IEvaluationTelemetryExclusiveLeaseHandle
    {
        public async ValueTask DisposeAsync()
        {
            lease._releaseStarted.TrySetResult();
            await lease._finishRelease.Task;
            if (lease._failRelease)
            {
                throw new IOException("Simulated external lease release failure.");
            }

            await handle.DisposeAsync();
        }
    }
}
