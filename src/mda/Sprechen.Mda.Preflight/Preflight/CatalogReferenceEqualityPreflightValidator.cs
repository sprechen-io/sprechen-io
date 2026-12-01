namespace Sprechen.Mda.Contracts.V1.Preflight;

/// <summary>
/// Vergleicht Kennung und Version einer Katalogreferenz ordinal
/// mit den Werten des geladenen Katalogs.
/// </summary>
internal sealed class CatalogReferenceEqualityPreflightValidator
{
    internal readonly record struct ReferenceField(string ReferencedValue, string LoadedValue, string Path, string Noun);

    public void Validate(
        List<PreflightIssue> errors,
        ReferenceField modelId,
        ReferenceField version)
    {
        ValidateField(errors, modelId);
        ValidateField(errors, version);
    }

    private static void ValidateField(List<PreflightIssue> errors, ReferenceField field)
    {
        if (!string.Equals(field.ReferencedValue, field.LoadedValue, StringComparison.Ordinal))
        {
            errors.Add(new PreflightIssue(
                Code: PreflightCodes.ErrorRefMissing,
                Message: $"VoiceInterface references {field.Noun} '{field.ReferencedValue}', but loaded catalog is '{field.LoadedValue}'.",
                Path: field.Path,
                Id: field.ReferencedValue));
        }
    }
}
