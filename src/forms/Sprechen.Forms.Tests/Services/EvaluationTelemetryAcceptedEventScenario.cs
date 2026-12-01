using System.Text.Json;
using Sprechen.EvaluationTelemetry.Ingestion;
using Sprechen.Mda.Contracts.V1.Preflight;
using Xunit;
using static Sprechen.Forms.Tests.Services.EvaluationTelemetryEventPayloadFixture;

namespace Sprechen.Forms.Tests.Services;

internal sealed class EvaluationTelemetryAcceptedEventScenario
{
    private readonly FakeLogger<EvaluationTelemetryAcceptedEventLogger> _logger = new();
    private readonly EvaluationTelemetryAcceptedEventLogger _sut;

    internal EvaluationTelemetryAcceptedEventScenario()
    {
        _sut = new EvaluationTelemetryAcceptedEventLogger(_logger);
    }

    internal EvaluationTelemetryEnvelopeBuilder Builder { get; } = new(new TelemetryEnvelopeSchemaValidator());

    internal List<string> LogEntries => _logger.LogEntries;

    internal string LogSingleAcceptedEvent(TelemetryEventPayload payload)
    {
        var accepted = AcceptAndLog(payload);

        Assert.True(accepted);
        return Assert.Single(LogEntries);
    }

    internal void AssertRejectedWithoutLogging(string eventName, string? dataJson)
    {
        var payload = CreatePayloadWithData(eventName, dataJson);

        Assert.False(AcceptAndLog(payload));
        Assert.Empty(LogEntries);
    }

    internal bool AcceptAndLog(TelemetryEventPayload payload)
    {
        EvaluationTelemetryEnvelopeBuildResult envelope;
        try
        {
            envelope = Builder.Build(payload);
        }
        catch (JsonException)
        {
            // Der Builder prüft die erzeugte Zeile gegen das Schema.
            // Bei einem Schemafehler ruft diese Testhilfe den Logger nicht auf.
            return false;
        }

        if (!envelope.Accepted)
        {
            return false;
        }

        _sut.LogAcceptedEnvelope(envelope);
        return true;
    }
}
