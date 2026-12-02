namespace Sprechen.Mda.Contracts.V1.FormSurfaces;

/// <summary>
/// Kennungen zur Zuordnung eines Felds zur Gruppe und Vertragsvariablen.
/// </summary>
public readonly record struct FormSurfaceFieldIdentity(
    string FieldId,
    string FieldGroupId,
    string VariableId = "");
