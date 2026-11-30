using System.Text.Json;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.Mda.Contracts.V1.Preflight;

/// <summary>
/// Liefert Formularbedingungen mit ihrem ursprünglichen Pfad in Prüfungsreihenfolge.
/// </summary>
internal static class FormConstraintSources
{
    internal static IEnumerable<(ConstraintDefinition Constraint, string Path)> EnumerateTyped(FormContract contract)
    {
        for (var i = 0; i < contract.Constraints.Count; i++)
        {
            yield return (contract.Constraints[i], $"$.constraints[{i}]");
        }

        for (var i = 0; i < contract.Fields.Count; i++)
        {
            var field = contract.Fields[i];
            if (field.FieldConstraints is null)
            {
                continue;
            }

            for (var j = 0; j < field.FieldConstraints.Count; j++)
            {
                yield return (field.FieldConstraints[j], $"$.fields[{i}].fieldConstraints[{j}]");
            }
        }
    }

    internal static IEnumerable<(JsonElement Constraint, string Path)> EnumerateInvariants(FormContract contract)
    {
        for (var i = 0; i < contract.Variables.Count; i++)
        {
            var variable = contract.Variables[i];
            if (variable.InvariantConstraints is null)
            {
                continue;
            }

            for (var j = 0; j < variable.InvariantConstraints.Count; j++)
            {
                yield return (variable.InvariantConstraints[j], $"$.variables[{i}].invariantConstraints[{j}]");
            }
        }
    }
}
