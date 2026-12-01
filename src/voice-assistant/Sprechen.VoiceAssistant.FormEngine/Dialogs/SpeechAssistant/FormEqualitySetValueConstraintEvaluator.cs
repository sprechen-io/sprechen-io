using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft skalare und mengenbezogene Gleichheitsbedingungen. Erwartete Mengen werden normalisiert. Tatsächliche Mengenwerte müssen bereits kanonisch vorliegen.
/// </summary>
internal sealed class FormEqualitySetValueConstraintEvaluator
{
    internal bool Supports(string kind)
    {
        return string.Equals(kind, ConstraintKinds.Equals, StringComparison.OrdinalIgnoreCase)
            || string.Equals(kind, ConstraintKinds.NotEquals, StringComparison.OrdinalIgnoreCase);
    }

    internal bool IsSatisfied(string kind, ConstraintDefinition constraint, FormValue value)
    {
        if (string.Equals(kind, ConstraintKinds.Equals, StringComparison.OrdinalIgnoreCase))
        {
            return IsEqualsSatisfied(constraint, value);
        }

        if (string.Equals(kind, ConstraintKinds.NotEquals, StringComparison.OrdinalIgnoreCase))
        {
            return IsNotEqualsSatisfied(constraint, value);
        }

        throw new InvalidOperationException($"Unsupported equality constraint kind '{kind}'.");
    }

    private static bool IsEqualsSatisfied(ConstraintDefinition constraint, FormValue value)
    {
        if (!FormConstraintJsonValueReader.TryGetAdditionalProperty(constraint, ConstraintPropertyNames.Value, out var expectedElement))
        {
            return true;
        }

        if (value.Kind == FormValueKind.Set)
        {
            return FormConstraintJsonValueReader.TryReadSetEntry(expectedElement, out var expectedSet)
                && value.Set.SequenceEqual(expectedSet);
        }

        if (!FormRuleEngine.TryParseConstValue(expectedElement, out var expectedValue))
        {
            return false;
        }

        return Equals(value, expectedValue);
    }

    private static bool IsNotEqualsSatisfied(ConstraintDefinition constraint, FormValue value)
    {
        if (!FormConstraintJsonValueReader.TryGetAdditionalProperty(constraint, ConstraintPropertyNames.Value, out var expectedElement))
        {
            return true;
        }

        if (value.Kind == FormValueKind.Set)
        {
            return FormConstraintJsonValueReader.TryReadSetEntry(expectedElement, out var expectedSet)
                && !value.Set.SequenceEqual(expectedSet);
        }

        if (!FormRuleEngine.TryParseConstValue(expectedElement, out var expectedValue))
        {
            return false;
        }

        return !Equals(value, expectedValue);
    }
}
