namespace Sprechen.VoiceAssistant.EvaluationTelemetry;

internal sealed class EvaluationConversationalPacingSignalData
{
    internal string? FieldId { get; init; }
    internal string? CommandId { get; init; }
    internal string? FailureReason { get; init; }
    internal string? RepairMode { get; init; }
    internal string? InputMode { get; init; }
    internal bool? Success { get; init; }
    internal int? AttemptNumber { get; init; }
    internal int? ResponseLatencyMs { get; init; }
    internal int? SttConfidencePercent { get; init; }
    internal string? InterruptedPromptId { get; init; }
}
