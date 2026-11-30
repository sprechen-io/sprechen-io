using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.EvaluationTelemetry.Ingestion;

/// <summary>
/// Prüft eingehende Ereignisse und bestätigt sie erst nach erfolgreicher Speicherung.
/// Validierungsfehler bleiben im Serverprotokoll.
/// </summary>
internal sealed class EvaluationTelemetryEventAcceptanceService : IEvaluationTelemetryEventAcceptanceService
{
    private readonly IEvaluationTelemetryEventStore _eventStore;
    private readonly EvaluationTelemetryEnvelopeReader _envelopeReader;
    private readonly EvaluationTelemetryEnvelopeBuilder _envelopeBuilder;
    private readonly EvaluationTelemetryAcceptedEventLogger _acceptedEventLogger;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<EvaluationTelemetryEventAcceptanceService> _logger;

    public EvaluationTelemetryEventAcceptanceService(
        IEvaluationTelemetryEventStore eventStore,
        EvaluationTelemetryEnvelopeReader envelopeReader,
        EvaluationTelemetryEnvelopeBuilder envelopeBuilder,
        EvaluationTelemetryAcceptedEventLogger acceptedEventLogger,
        TimeProvider timeProvider,
        ILogger<EvaluationTelemetryEventAcceptanceService> logger)
    {
        _eventStore = eventStore ?? throw new ArgumentNullException(nameof(eventStore));
        _envelopeReader = envelopeReader ?? throw new ArgumentNullException(nameof(envelopeReader));
        _envelopeBuilder = envelopeBuilder ?? throw new ArgumentNullException(nameof(envelopeBuilder));
        _acceptedEventLogger = acceptedEventLogger ?? throw new ArgumentNullException(nameof(acceptedEventLogger));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task<EvaluationTelemetryEventAcceptanceResult> AcceptPublicAsync(
        Stream requestBody,
        CancellationToken cancellationToken = default)
    {
        return AcceptAsync(requestBody, EvaluationTelemetryAdmissionTrustClass.Public, cancellationToken);
    }

    public Task<EvaluationTelemetryEventAcceptanceResult> AcceptOperationalProbeAsync(
        Stream requestBody,
        CancellationToken cancellationToken = default)
    {
        return AcceptAsync(requestBody, EvaluationTelemetryAdmissionTrustClass.OperationalProbe, cancellationToken);
    }

    private async Task<EvaluationTelemetryEventAcceptanceResult> AcceptAsync(
        Stream requestBody,
        EvaluationTelemetryAdmissionTrustClass admissionTrustClass,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requestBody);

        var (payload, exceedsSizeLimit) = await _envelopeReader.ReadAsync(
                requestBody,
                admissionTrustClass,
                _logger,
                cancellationToken)
            .ConfigureAwait(false);
        if (payload is null)
        {
            return exceedsSizeLimit ? TooLarge() : Invalid();
        }

        // Der Server setzt den Empfangszeitpunkt selbst in seiner Ortszeit.
        // Vom Absender mitgelieferte Zeitpunkte werden bereits bei der Schemaprüfung abgelehnt.
        var stampedPayload = payload with
        {
            RecordReceivedAt = _timeProvider.GetLocalNow().ToString(
                TelemetryRecordReceivedAt.Representation,
                CultureInfo.InvariantCulture),
        };

        EvaluationTelemetryEnvelopeBuildResult envelope;
        try
        {
            envelope = _envelopeBuilder.Build(stampedPayload);
        }
        catch (JsonException exception)
        {
            // Ein Fehler der erzeugten Zeile wird intern protokolliert.
            // Nach außen bleibt es beim allgemeinen Ungültigkeitscode.
            _logger.LogError(exception, "Built a non-canonical evaluation telemetry envelope from an accepted payload.");
            return Invalid();
        }

        if (!envelope.Accepted)
        {
            // Die Übergangsprüfung liefert ihren konkreten Ablehnungsgrund nur ins Serverprotokoll.
            _logger.LogWarning(
                "Refused an evaluation telemetry payload by {ErrorCode}.",
                envelope.ErrorCode);
            return Invalid();
        }

        EvaluationTelemetryEventStoreStatus storeStatus;
        try
        {
            storeStatus = await _eventStore.AcceptAsync(
                new EvaluationTelemetryLedgerRecord(
                    envelope.EventId,
                    envelope.ParticipantId,
                    envelope.TaskId,
                    envelope.Condition,
                    envelope.JsonLine),
                cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist evaluation telemetry event {EventId}.", envelope.EventId);
            return Unavailable();
        }

        switch (storeStatus)
        {
            case EvaluationTelemetryEventStoreStatus.Persisted:
                _acceptedEventLogger.LogAcceptedEnvelope(envelope);
                return new EvaluationTelemetryEventAcceptanceResult(
                    EvaluationTelemetryEventAcceptanceStatus.Accepted);
            case EvaluationTelemetryEventStoreStatus.AlreadyPresent:
                return new EvaluationTelemetryEventAcceptanceResult(
                    EvaluationTelemetryEventAcceptanceStatus.AlreadyAccepted);
            case EvaluationTelemetryEventStoreStatus.Conflicting:
                return new EvaluationTelemetryEventAcceptanceResult(
                    EvaluationTelemetryEventAcceptanceStatus.Conflicting,
                    TelemetryIngestionErrorCodes.EventConflict);
            case EvaluationTelemetryEventStoreStatus.Unavailable:
                return Unavailable();
            default:
                throw new InvalidOperationException($"Unsupported event-store status '{storeStatus}'.");
        }
    }

    private static EvaluationTelemetryEventAcceptanceResult Invalid()
    {
        return new EvaluationTelemetryEventAcceptanceResult(
            EvaluationTelemetryEventAcceptanceStatus.Invalid,
            TelemetryIngestionErrorCodes.PayloadInvalid);
    }

    private static EvaluationTelemetryEventAcceptanceResult TooLarge()
    {
        return new EvaluationTelemetryEventAcceptanceResult(
            EvaluationTelemetryEventAcceptanceStatus.PayloadTooLarge,
            TelemetryIngestionErrorCodes.PayloadTooLarge);
    }

    private static EvaluationTelemetryEventAcceptanceResult Unavailable()
    {
        return new EvaluationTelemetryEventAcceptanceResult(
            EvaluationTelemetryEventAcceptanceStatus.Unavailable,
            TelemetryIngestionErrorCodes.StoreUnavailable);
    }
}
