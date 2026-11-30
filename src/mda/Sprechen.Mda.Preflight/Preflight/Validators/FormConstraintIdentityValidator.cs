using System.Text.Json;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.Mda.Contracts.V1.Preflight;

/// <summary>
/// Prüft doppelte Kennungen von Formular-, Feld- und Variablenbedingungen
/// im gemeinsamen Namensraum des Formularvertrags.
/// </summary>
internal sealed class FormConstraintIdentityValidator
{
    public void Validate(FormContract contract, HashSet<string> constraintsById, List<PreflightIssue> errors)
    {
        foreach (var (constraint, path) in FormConstraintSources.EnumerateTyped(contract))
        {
            RegisterConstraintId(constraint.ConstraintId, path, constraintsById, errors);
        }

        foreach (var (constraint, path) in FormConstraintSources.EnumerateInvariants(contract))
        {
            if (constraint.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var constraintId = PreflightJsonValueReader.TryGetString(constraint, "constraintId");
            if (!string.IsNullOrWhiteSpace(constraintId))
            {
                RegisterConstraintId(constraintId, path, constraintsById, errors);
            }
        }
    }

    private static void RegisterConstraintId(
        string constraintId,
        string path,
        HashSet<string> constraintsById,
        List<PreflightIssue> errors)
    {
        if (!constraintsById.Add(constraintId))
        {
            errors.Add(new PreflightIssue(
                Code: PreflightCodes.ErrorIdDuplicate,
                Message: $"Duplicate constraintId '{constraintId}'.",
                Path: $"{path}.constraintId",
                Id: constraintId));
        }
    }
}
