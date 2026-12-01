namespace Sprechen.Speech.App.GrpcInfrastructure.Services;

/// <summary>
/// Serialisiert die PCM-Wiedergabe und hält das Abbruchsignal einer Ansage bis nach ihrer Rückmeldung.
/// </summary>
internal sealed class TextToSpeechPlaybackLifetime
{
    private readonly SemaphoreSlim _playbackGate = new(1, 1);
    private readonly IBargeInCoordinator _bargeInCoordinator;
    private readonly ITextToSpeechPlaybackState _playbackState;
    private readonly TextToSpeechPlaybackCancellationState _playbackCancellation;

    public TextToSpeechPlaybackLifetime(
        IBargeInCoordinator bargeInCoordinator,
        ITextToSpeechPlaybackState playbackState,
        TextToSpeechPlaybackCancellationState playbackCancellation)
    {
        _bargeInCoordinator = bargeInCoordinator ?? throw new ArgumentNullException(nameof(bargeInCoordinator));
        _playbackState = playbackState ?? throw new ArgumentNullException(nameof(playbackState));
        _playbackCancellation = playbackCancellation ?? throw new ArgumentNullException(nameof(playbackCancellation));
    }

    public async Task RunAsync(
        Func<CancellationToken, Task<bool>> playAsync,
        Func<CancellationToken, Task> onFirstPcmTimeoutAsync,
        CancellationToken cancellationToken)
    {
        var playbackCts = _playbackCancellation.Replace();
        try
        {
            await _playbackGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            using var intentionalCts = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken, playbackCts.Token, _bargeInCoordinator.Token);
            var intentionalToken = intentionalCts.Token;
            bool timedOut;
            try
            {
                _playbackState.NotifyPlaybackStarted();
                timedOut = await playAsync(intentionalToken).ConfigureAwait(false);
            }
            finally
            {
                _playbackState.NotifyPlaybackCompleted();
                _playbackGate.Release();
            }

            if (timedOut)
            {
                // Der Timeout-Klang kann eine neue Ansage auslösen, während das Abbruchsignal noch gilt.
                await onFirstPcmTimeoutAsync(intentionalToken).ConfigureAwait(false);
            }
        }
        finally
        {
            _playbackCancellation.DisposeIfCurrent(playbackCts);
        }
    }
}
