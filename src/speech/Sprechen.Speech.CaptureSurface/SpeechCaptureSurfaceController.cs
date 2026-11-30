using Microsoft.Extensions.Logging;
using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.Speech.CaptureSurface;

/// <summary>
/// Verarbeitet Betätigungen der Aufnahmeoberfläche und koordiniert Start, Umschalten und Fehler,
/// damit konkurrierende Betätigungen nicht mehrere Assistentenstarts auslösen.
/// </summary>
public sealed class SpeechCaptureSurfaceController :
    ISpeechCaptureSurfaceController,
    ISpeechCaptureSurfacePressController,
    IDisposable
{
    private readonly ISpeechAssistantService _speechAssistant;
    private readonly SpeechCaptureSurfaceFeedbackPublisher _feedbackPublisher;
    private readonly IEarconPlayer _earconPlayer;
    private readonly IPcmAudioPlayer _pcmAudioPlayer;
    private readonly ILogger<SpeechCaptureSurfaceController> _logger;
    private readonly SemaphoreSlim _pressGate = new(1, 1);
    private bool _started;
    private bool _disposed;

    public SpeechCaptureSurfaceController(
        ISpeechAssistantService speechAssistant,
        ISpeechCaptureFeedback speechCaptureFeedback,
        IMicrophoneRecorder microphoneRecorder,
        IEarconPlayer earconPlayer,
        IPcmAudioPlayer pcmAudioPlayer,
        ILogger<SpeechCaptureSurfaceController> logger)
    {
        _speechAssistant = speechAssistant ?? throw new ArgumentNullException(nameof(speechAssistant));
        ArgumentNullException.ThrowIfNull(speechCaptureFeedback);
        ArgumentNullException.ThrowIfNull(microphoneRecorder);
        _earconPlayer = earconPlayer ?? throw new ArgumentNullException(nameof(earconPlayer));
        _pcmAudioPlayer = pcmAudioPlayer ?? throw new ArgumentNullException(nameof(pcmAudioPlayer));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _feedbackPublisher = new SpeechCaptureSurfaceFeedbackPublisher(speechCaptureFeedback, microphoneRecorder, logger);
    }

    public async ValueTask HandlePressAsync(CancellationToken cancellationToken)
    {
        ThrowIfDisposed();

        var previousState = _feedbackPublisher.ActivationState;
        var shouldPublishStarting = previousState is SpeechAssistantActivationState.NotStarted or SpeechAssistantActivationState.Failed;

        await _pressGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfDisposed();

            previousState = _feedbackPublisher.ActivationState;
            shouldPublishStarting = previousState is SpeechAssistantActivationState.NotStarted or SpeechAssistantActivationState.Failed;
            if (previousState == SpeechAssistantActivationState.Failed)
            {
                _started = false;
            }

            if (shouldPublishStarting)
            {
                await _feedbackPublisher.SetActivationStateAsync(SpeechAssistantActivationState.Starting).ConfigureAwait(false);
            }

            try
            {
                var startedDuringPress = false;
                if (!_started)
                {
                    // Die erste Nutzergeste soll beide Audioausgänge aktivieren und vorbereiten, damit der erste Ton
                    // auf einem kalten Gerät nicht abgeschnitten wird. Earcon-Vorbereitung ist optional.
                    // Ein Fehler beim Vorbereiten der Sprachausgabe muss den Start scheitern lassen.
                    await WarmEarconEndpointAsync(cancellationToken).ConfigureAwait(false);
                    await WarmTtsOutputEndpointAsync(cancellationToken).ConfigureAwait(false);

                    var startOutcome = await _speechAssistant.StartAsync(cancellationToken).ConfigureAwait(false);
                    if (startOutcome == SpeechAssistantStartOutcome.CancelledAtEntry)
                    {
                        // Nach Abbruch am Einstieg läuft keine Sitzung. Der Startmerker bleibt ungesetzt
                        // und die Oberfläche kehrt zum Ausgangszustand zurück, damit die nächste Betätigung
                        // den Einstieg erneut startet und keine nicht vorhandene Sitzung umschaltet.
                        await _feedbackPublisher.SetActivationStateAsync(SpeechAssistantActivationState.NotStarted).ConfigureAwait(false);
                        return;
                    }

                    _started = true;
                    startedDuringPress = true;
                }

                if (startedDuringPress)
                {
                    await _feedbackPublisher.SetActivationStateAsync(SpeechAssistantActivationState.Ready).ConfigureAwait(false);
                    return;
                }

                var nextActivationState = await _speechAssistant.ToggleVoiceInputAsync(cancellationToken).ConfigureAwait(false);
                await _feedbackPublisher.SetActivationStateAsync(nextActivationState).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                if (shouldPublishStarting && _feedbackPublisher.ActivationState == SpeechAssistantActivationState.Starting)
                {
                    await _feedbackPublisher.SetActivationStateAsync(previousState).ConfigureAwait(false);
                }

                throw;
            }
            catch (Exception ex)
            {
                await _feedbackPublisher.PublishFailureAsync(ex, shouldPublishStarting).ConfigureAwait(false);
            }
        }
        finally
        {
            try
            {
                _pressGate.Release();
            }
            catch (ObjectDisposedException)
            {
                // Eine gleichzeitige Freigabe des Controllers kann die Sperre während des Abschlusses beseitigen.
            }
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _pressGate.Dispose();
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(SpeechCaptureSurfaceController));
        }
    }

    private async Task WarmEarconEndpointAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _earconPlayer.WarmupAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Die Vorbereitung mindert abgeschnittene Signalanfänge, ist aber für den Start
            // nicht zwingend. Schlägt sie fehl, versucht der erste Abspielaufruf erneut,
            // den Audioausgang zu aktivieren.
            _logger.LogDebug(ex, "Earcon endpoint warmup after the first speech surface press did not complete.");
        }
    }

    private Task WarmTtsOutputEndpointAsync(CancellationToken cancellationToken)
        => _pcmAudioPlayer.WarmupAsync(cancellationToken).AsTask();
}
