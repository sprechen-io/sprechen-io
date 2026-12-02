namespace Sprechen.Mda.Contracts.V1.FormSurfaces;

/// <summary>
/// Sprache, Kennungen und Anzeigenamen der Formularoberfläche.
/// </summary>
public readonly record struct FormSurfaceSnapshotIdentity(
    string IsoCode,
    string ApplicationId,
    string ApplicationDisplayName,
    string FormId,
    string FormDisplayName);
