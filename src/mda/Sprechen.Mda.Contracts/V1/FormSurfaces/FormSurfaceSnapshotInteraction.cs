namespace Sprechen.Mda.Contracts.V1.FormSurfaces;

/// <summary>
/// Eingabewerte, Fokus und Status der Formularoberfläche zum Zeitpunkt der Aufnahme.
/// </summary>
public readonly record struct FormSurfaceSnapshotInteraction(
    IReadOnlyDictionary<string, FormSurfaceFieldValue>? FieldValuesById,
    string? FocusedFieldId,
    IReadOnlyDictionary<string, FormSurfaceFieldStatus>? FieldStatusesById,
    IReadOnlyDictionary<string, FormSurfaceFieldGroupStatus>? FieldGroupStatusesById);
