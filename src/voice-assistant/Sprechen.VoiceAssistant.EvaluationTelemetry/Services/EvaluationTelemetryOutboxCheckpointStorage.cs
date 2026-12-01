using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sprechen.VoiceAssistant.EvaluationTelemetry;

/// <summary>
/// Liest und schreibt Checkpoints nach dem dauerhaften Vertrag der Outbox.
/// </summary>
internal sealed class EvaluationTelemetryOutboxCheckpointStorage
{
    private static readonly JsonSerializerOptions CheckpointSerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    private readonly IEvaluationTelemetryOutboxStore _store;
    private readonly EvaluationTelemetryStoredEventFactory _eventFactory;
    private readonly EvaluationTelemetryCheckpointValidator _validator;

    internal EvaluationTelemetryOutboxCheckpointStorage(
        IEvaluationTelemetryOutboxStore store,
        EvaluationTelemetryStoredEventFactory eventFactory,
        EvaluationTelemetryCheckpointValidator validator)
    {
        _store = store;
        _eventFactory = eventFactory;
        _validator = validator;
    }

    internal EvaluationTelemetryOutboxCheckpoint? Read(string storageKey)
    {
        var serialized = _store.Read(storageKey);
        if (string.IsNullOrWhiteSpace(serialized))
        {
            return null;
        }

        _validator.ValidateSerializedCheckpoint(serialized);
        var checkpoint = JsonSerializer.Deserialize<EvaluationTelemetryOutboxCheckpoint>(
            serialized,
            CheckpointSerializerOptions)
            ?? throw new JsonException("Evaluation checkpoint body is null.");
        _validator.Validate(storageKey, checkpoint);
        if (checkpoint.IsTaskRun)
        {
            _eventFactory.RestoreClientOffsetClockIfAbsent(
                checkpoint.SessionId,
                checkpoint.ClientOffsetElapsedMs);
        }

        return checkpoint;
    }

    internal EvaluationTelemetryOutboxCheckpoint Write(EvaluationTelemetryOutboxCheckpoint checkpoint)
    {
        if (checkpoint.IsTaskRun)
        {
            checkpoint = checkpoint with
            {
                ClientOffsetElapsedMs = _eventFactory.ReadClientOffsetMs(checkpoint.SessionId),
            };
        }

        _validator.Validate(checkpoint.StorageKey, checkpoint);
        var serialized = JsonSerializer.Serialize(checkpoint, CheckpointSerializerOptions);
        _store.Write(checkpoint.StorageKey, serialized);
        return checkpoint;
    }

    internal void Delete(string storageKey) => _store.Delete(storageKey);
}
