using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Sprechen.Mda.Contracts.V1.Preflight;
using Sprechen.Mda.Contracts.V1.Telemetry;

namespace Sprechen.EvaluationTelemetry.Ingestion;

/// <summary>
/// Liest den begrenzten Ereignisumschlag und prüft ihn für den jeweiligen Zugangsweg.
/// </summary>
internal sealed class EvaluationTelemetryEnvelopeReader(
    TelemetryEnvelopeSchemaValidator schemaValidator,
    EvaluationTelemetryIngressCondition ingressCondition)
{
    internal async Task<(TelemetryEventPayload? Payload, bool ExceedsSizeLimit)> ReadAsync(
        Stream requestBody,
        EvaluationTelemetryAdmissionTrustClass admissionTrustClass,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        TelemetryEventPayload? payload;
        try
        {
            await using var boundedBody = new MemoryStream();
            var buffer = new byte[8192];
            while (true)
            {
                var bytesRead = await requestBody.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
                if (bytesRead == 0)
                {
                    break;
                }

                if (boundedBody.Length + bytesRead > EvaluationTelemetryIngestionLimits.MaximumEnvelopeBytes)
                {
                    return (null, true);
                }

                await boundedBody.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken)
                    .ConfigureAwait(false);
            }

            var serializedEnvelope = Encoding.UTF8.GetString(boundedBody.ToArray());
            var refusal = schemaValidator.DescribeRefusal(serializedEnvelope);
            if (refusal.Length > 0)
            {
                // Der konkrete Ablehnungsgrund bleibt für die Diagnose im Serverprotokoll.
                logger.LogWarning("Refused an evaluation telemetry envelope: {Refusal}", refusal);
                return (null, false);
            }

            boundedBody.Position = 0;
            payload = await JsonSerializer.DeserializeAsync<TelemetryEventPayload>(
                boundedBody,
                TelemetryEventPayload.ReadOptions,
                cancellationToken).ConfigureAwait(false);
        }
        catch (JsonException)
        {
            return (null, false);
        }

        if (payload is null
            || !string.Equals(payload.Condition, ingressCondition.CanonicalValue, StringComparison.Ordinal)
            || !EvaluationTelemetryProvenanceAdmissionPolicy.IsAllowed(admissionTrustClass, payload.RecordProvenance))
        {
            return (null, false);
        }

        return (payload, false);
    }
}
