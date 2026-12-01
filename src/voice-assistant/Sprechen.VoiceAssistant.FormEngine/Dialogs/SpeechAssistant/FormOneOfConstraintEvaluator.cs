using System.Text.Json;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft, ob ein Wert zu mindestens einem zulässigen Eintrag passt. Bei Mengen beschreibt jeder Eintrag eine vollständige zulässige Menge.
/// </summary>
internal sealed class FormOneOfConstraintEvaluator
{
    public bool IsSatisfied(ConstraintDefinition constraint, FormValue value)
    {
        if (!FormConstraintJsonValueReader.TryGetAdditionalProperty(constraint, ConstraintPropertyNames.Values, out var valuesElement)
            || valuesElement.ValueKind != JsonValueKind.Array)
        {
            return true;
        }

        foreach (var element in valuesElement.EnumerateArray())
        {
            // Jeden erwarteten Eintrag als vollständige zulässige Menge normalisieren. Ein
            // skalarer Eintrag wird zur einelementigen Menge. Mindestens ein gleicher Eintrag
            // genügt. Der tatsächliche Mengenwert muss bereits in kanonischer Reihenfolge vorliegen.
            if (value.Kind == FormValueKind.Set)
            {
                if (FormConstraintJsonValueReader.TryReadSetEntry(element, out var expectedSet) && value.Set.SequenceEqual(expectedSet))
                {
                    return true;
                }

                continue;
            }

            if (!FormRuleEngine.TryParseConstValue(element, out var expected))
            {
                continue;
            }

            if (Equals(value, expected))
            {
                return true;
            }
        }

        return false;
    }
}
