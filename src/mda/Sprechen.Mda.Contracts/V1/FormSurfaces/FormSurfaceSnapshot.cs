using System.Text.Json.Serialization;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.Mda.Contracts.V1.FormSurfaces;

/// <summary>
/// Momentaufnahme der Formularoberfläche mit Werten, Fokus und Status einer Sprachsitzung.
/// </summary>
public sealed record FormSurfaceSnapshot
{
    [JsonPropertyName("stage")]
    public FormSurfaceStage Stage { get; init; }

    [JsonPropertyName("isoCode")]
    public string IsoCode { get; init; } = string.Empty;

    [JsonPropertyName("applicationId")]
    public string ApplicationId { get; init; } = string.Empty;

    [JsonPropertyName("applicationDisplayName")]
    public string ApplicationDisplayName { get; init; } = string.Empty;

    [JsonPropertyName("formId")]
    public FormId FormId { get; init; }

    [JsonPropertyName("formDisplayName")]
    public string FormDisplayName { get; init; } = string.Empty;

    [JsonPropertyName("formProjection")]
    public FormSurfaceDefinition FormProjection { get; init; } = new();

    [JsonPropertyName("fieldValuesById")]
    public Dictionary<string, FormSurfaceFieldValue> FieldValuesById { get; init; } = new(StringComparer.Ordinal);

    [JsonPropertyName("focusedFieldId")]
    public FieldId? FocusedFieldId { get; init; }

    [JsonPropertyName("fieldStatusesById")]
    public Dictionary<string, FormSurfaceFieldStatus> FieldStatusesById { get; init; } = new(StringComparer.Ordinal);

    [JsonPropertyName("fieldGroupStatusesById")]
    public Dictionary<string, FormSurfaceFieldGroupStatus> FieldGroupStatusesById { get; init; } = new(StringComparer.Ordinal);

    public FormSurfaceSnapshot()
    {
    }

    public FormSurfaceSnapshot(
        FormSurfaceStage stage,
        FormSurfaceSnapshotIdentity identity,
        FormSurfaceDefinition? projection,
        FormSurfaceSnapshotInteraction interaction)
    {
        Stage = stage;
        IsoCode = identity.IsoCode ?? string.Empty;
        ApplicationId = identity.ApplicationId ?? string.Empty;
        ApplicationDisplayName = identity.ApplicationDisplayName ?? string.Empty;
        FormId = string.IsNullOrWhiteSpace(identity.FormId) ? default : FormId.From(identity.FormId);
        FormDisplayName = identity.FormDisplayName ?? string.Empty;
        FormProjection = projection ?? new FormSurfaceDefinition();
        FieldValuesById = interaction.FieldValuesById is null
            ? new Dictionary<string, FormSurfaceFieldValue>(StringComparer.Ordinal)
            : new Dictionary<string, FormSurfaceFieldValue>(interaction.FieldValuesById, StringComparer.Ordinal);
        FocusedFieldId = string.IsNullOrWhiteSpace(interaction.FocusedFieldId) ? null : FieldId.From(interaction.FocusedFieldId);
        FieldStatusesById = interaction.FieldStatusesById is null
            ? new Dictionary<string, FormSurfaceFieldStatus>(StringComparer.Ordinal)
            : new Dictionary<string, FormSurfaceFieldStatus>(interaction.FieldStatusesById, StringComparer.Ordinal);
        FieldGroupStatusesById = interaction.FieldGroupStatusesById is null
            ? new Dictionary<string, FormSurfaceFieldGroupStatus>(StringComparer.Ordinal)
            : new Dictionary<string, FormSurfaceFieldGroupStatus>(interaction.FieldGroupStatusesById, StringComparer.Ordinal);
    }
}
