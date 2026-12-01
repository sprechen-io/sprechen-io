using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.Mda.Contracts.V1.Preflight;

/// <summary>
/// Wendet die Bedingungsprüfung auf Formular-, Feld- und Variablenbedingungen
/// mit den bekannten Feld- und Variablenreferenzen an.
/// </summary>
internal sealed class FormConstraintReferenceValidator(FormConstraintValidator constraintValidator)
{
    private readonly FormConstraintValidator _constraintValidator = constraintValidator ?? throw new ArgumentNullException(nameof(constraintValidator));

    public void Validate(FormContract contract, FormContractPreflightIndex index, List<PreflightIssue> errors, List<PreflightIssue> warnings)
    {
        foreach (var (constraint, path) in FormConstraintSources.EnumerateTyped(contract))
        {
            _constraintValidator.Validate(constraint, path, index.VariablesById, index.FieldsById, errors, warnings);
        }

        foreach (var (constraint, path) in FormConstraintSources.EnumerateInvariants(contract))
        {
            _constraintValidator.Validate(constraint, path, index.VariablesById, index.FieldsById, errors, warnings);
        }
    }
}
