using Sprechen.Speech.App.Contracts.Services;
using Sprechen.VoiceAssistant.EvaluationTelemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests;

internal sealed class EvaluationTelemetryTestOutboxConfiguration
{
    internal IEvaluationTelemetryOutboxStore? Store { get; init; }
    internal IEvaluationTelemetryDeliveryTransport? Transport { get; init; }
    internal IEvaluationTelemetryExclusiveLease? ExclusiveLease { get; init; }
    internal IEvaluationTelemetryRetryDelay? RetryDelay { get; init; }
    internal EvaluationTelemetryOptions? Options { get; init; }
    internal IOperationalProbeSession? OperationalProbeSession { get; init; }
}
