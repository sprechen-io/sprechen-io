using Microsoft.Extensions.Logging;

namespace Sprechen.Speech.CaptureSurface;

internal sealed class SpeechCaptureSurfaceFeedbackPublisher
{
    private readonly ISpeechCaptureFeedback _speechCaptureFeedback;
    private readonly IMicrophoneRecorder _microphoneRecorder;
    private readonly ILogger<SpeechCaptureSurfaceController> _logger;

    public SpeechCaptureSurfaceFeedbackPublisher(
        ISpeechCaptureFeedback speechCaptureFeedback,
        IMicrophoneRecorder microphoneRecorder,
        ILogger<SpeechCaptureSurfaceController> logger)
    {
        _speechCaptureFeedback = speechCaptureFeedback;
        _microphoneRecorder = microphoneRecorder;
        _logger = logger;
    }

    public SpeechAssistantActivationState ActivationState => _speechCaptureFeedback.ActivationState;

    public ValueTask SetActivationStateAsync(SpeechAssistantActivationState activationState)
        => _speechCaptureFeedback.SetActivationStateAsync(activationState);

    public async ValueTask PublishFailureAsync(Exception ex, bool shouldPublishStarting)
    {
        _logger.LogError(ex, "Failed to initialize the speech assistant after a speech surface press.");

        // Vor der Fehlermeldung die Gerätefreigabe versuchen,
        // damit eine fehlgeschlagene Initialisierung keine Aufnahme zurücklässt.
        await ReleaseMicrophoneSafelyAsync().ConfigureAwait(false);
        await _speechCaptureFeedback.SetActivationStateAsync(SpeechAssistantActivationState.Failed).ConfigureAwait(false);

        // Die typisierten Fehler bestimmen die Rückmeldung. Unbekannte Ausnahmen bleiben
        // unspezifiziert, damit ein DOM-Fehlerwort in einer Ausgabediagnose nicht irrtümlich
        // als fehlende Mikrofonberechtigung eingeordnet wird.
        var errorCode = ex switch
        {
            MicrophoneAcquisitionException
            {
                Code: MicrophoneAcquisitionFailureCode.PermissionDenied
            } => SpeechErrorCode.MicrophonePermissionDenied,
            MicrophoneAcquisitionException
            {
                Code: MicrophoneAcquisitionFailureCode.DeviceNotFound
            } => SpeechErrorCode.MicrophoneUnavailable,
            SpeechErrorException
            {
                ErrorCode: SpeechErrorCode.MicrophonePermissionDenied or
                    SpeechErrorCode.MicrophoneUnavailable
            } speechError => speechError.ErrorCode,
            // Vor der Bereitschaft erhalten Anbieter- und Wiedergabefehler die allgemeine
            // Startrückmeldung. Die reguläre Anbieterrückmeldung würde fälschlich behaupten,
            // der noch nicht gestartete Assistent höre bereits wieder zu.
            SpeechErrorException when shouldPublishStarting => SpeechErrorCode.Unspecified,
            SpeechErrorException speechError => speechError.ErrorCode,
            _ => SpeechErrorCode.Unspecified
        };
        await _speechCaptureFeedback.ReportFailureAsync(errorCode, BuildDiagnosticSummary(ex)).ConfigureAwait(false);
    }

    private async Task ReleaseMicrophoneSafelyAsync()
    {
        try
        {
            await _microphoneRecorder.ReleaseAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception releaseException)
        {
            // Ein Fehler bei der Gerätefreigabe darf die Rückmeldung
            // zum ursprünglichen Startfehler nicht verdecken.
            _logger.LogDebug(releaseException, "Microphone release after a failed speech surface press did not complete.");
        }
    }

    private static string BuildDiagnosticSummary(Exception exception)
    {
        // Nicht lokalisierte Nutzlast ausschließlich für Diagnose und Protokolle.
        // Die gesprochene Rückmeldung wird aus dem Fehlercode lokalisiert, nicht aus diesem Text.
        return $"{exception.GetType().Name}: {exception.Message}";
    }
}
