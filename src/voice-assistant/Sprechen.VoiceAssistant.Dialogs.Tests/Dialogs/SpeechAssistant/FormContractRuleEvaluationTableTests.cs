using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;
using Xunit;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormContractRuleTableScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Vergleicht die Validierung der Sprachoberfläche mit einer gemeinsamen Solltabelle für beide Anwendungskanäle.
/// Gleiche Eingaben und Regeln sollen gleich bewertet werden, damit Unterschiede der Laufzeiten
/// den Vergleich der Fehler nicht verfälschen. Geprüft wird der Einstieg in die Regelvalidierung
/// einschließlich Wertumwandlung, nicht nur ein einzelner Regelauswerter.
/// </summary>
[Collection(nameof(FormContractRuleEvaluationTableTests))]
public sealed class FormContractRuleEvaluationTableTests
{
    [Fact]
    public void PatternRule_IsBrokenExactlyWhereTheTableSaysItIs()
    {
        using var table = LoadTable();

        foreach (var authoredCase in table.RootElement.GetProperty("patternRuleCases").EnumerateArray())
        {
            AssertMatchesTable(authoredCase, IsBroken(authoredCase, PatternConstraint(Pattern(authoredCase))));
        }
    }

    [Fact]
    public void LengthRule_IsBrokenExactlyWhereTheTableSaysItIs()
    {
        using var table = LoadTable();

        foreach (var authoredCase in table.RootElement.GetProperty("lengthRuleCases").EnumerateArray())
        {
            foreach (var constraint in LengthConstraints(authoredCase))
            {
                AssertMatchesTable(authoredCase, IsBroken(authoredCase, constraint));
            }
        }
    }

    [Fact]
    public void ChoiceRule_IsBrokenExactlyWhereTheTableSaysItIs()
    {
        using var table = LoadTable();

        foreach (var authoredCase in table.RootElement.GetProperty("choiceRuleCases").EnumerateArray())
        {
            AssertMatchesTable(authoredCase, IsBroken(authoredCase, ChoiceConstraint(authoredCase)));
        }
    }

    [Fact]
    public void BoundedRule_IsBrokenExactlyWhereTheTableSaysItIs()
    {
        using var table = LoadTable();

        // Abweichungen aller Zeilen sammeln, damit Unterschiede bei mehreren Werttypen gemeinsam sichtbar werden.
        var disagreements = new List<string>();
        foreach (var authoredCase in table.RootElement.GetProperty("boundedRuleCases").EnumerateArray())
        {
            CollectDisagreement(disagreements, authoredCase, IsBroken(authoredCase, BoundedConstraint(authoredCase)), "the value the field carries");
        }

        Assert.True(disagreements.Count == 0, string.Join(Environment.NewLine, disagreements));
    }

    [Fact]
    public void BlankField_BreaksExactlyTheRulesTheTableSaysItBreaks()
    {
        using var table = LoadTable();

        // Abweichungen bei leeren Werten gesammelt melden, statt nach dem ersten Fall abzubrechen.
        var disagreements = new List<string>();
        foreach (var authoredCase in table.RootElement.GetProperty("blankValueCases").EnumerateArray())
        {
            var constraint = BlankFieldConstraint(authoredCase);

            // Die Erwartung muss sowohl für einen geleerten als auch für einen nie gesetzten Wert gelten.
            CollectDisagreement(disagreements, authoredCase, IsBroken(authoredCase, constraint, isValueSet: true), "a field that was filled and emptied again");
            CollectDisagreement(disagreements, authoredCase, IsBroken(authoredCase, constraint, isValueSet: false), "a field nobody ever touched");
        }

        Assert.True(disagreements.Count == 0, string.Join(Environment.NewLine, disagreements));
    }

    [Fact]
    public void ValueType_StatesExactlyTheRulesTheTableSaysItStates()
    {
        using var table = LoadTable();

        // Fehlende und zusätzliche abgeleitete Regeln sammeln. Abweichende Eigenschaften
        // einer vorhandenen Regel werden unmittelbar geprüft.
        var disagreements = new List<string>();
        foreach (var authoredCase in table.RootElement.GetProperty("valueTypeStatedRuleCases").EnumerateArray())
        {
            var caseName = authoredCase.GetProperty("case").GetString();
            var derivedById = FormValueTypeStatedRules
                .From(VariableWithValueType(authoredCase.GetProperty("valueType")))
                .ToDictionary(rule => rule.ConstraintId, StringComparer.Ordinal);

            foreach (var expected in authoredCase.GetProperty("expectedRules").EnumerateArray())
            {
                var constraintId = expected.GetProperty("constraintId").GetString()!;
                if (!derivedById.Remove(constraintId, out var derived))
                {
                    disagreements.Add($"'{caseName}': the table says this value type states '{constraintId}', this channel states no such rule.");
                    continue;
                }

                var boundName = expected.GetProperty("boundName").GetString()!;
                Assert.True(
                    derived.Code == expected.GetProperty("code").GetString()
                        && derived.Severity.ToWireToken() == expected.GetProperty("severity").GetString()
                        && derived.Kind.ToWireToken() == expected.GetProperty("ruleKind").GetString()
                        && derived.Scope == ConstraintScope.Field
                        && FormConstraintJsonValueReader.TryGetAdditionalProperty(derived, boundName, out var bound)
                        && bound.GetRawText() == expected.GetProperty("bound").GetRawText(),
                    $"'{caseName}': this channel states '{constraintId}' as another rule than the table does.");
            }

            foreach (var surplus in derivedById.Keys)
            {
                disagreements.Add($"'{caseName}': this channel states '{surplus}', a rule the table does not give this value type.");
            }
        }

        Assert.True(disagreements.Count == 0, string.Join(Environment.NewLine, disagreements));
    }

    private static void CollectDisagreement(List<string> disagreements, JsonElement authoredCase, bool actualBroken, string asCaptured)
    {
        var expectedBroken = authoredCase.GetProperty("expectedBroken").GetBoolean();
        if (expectedBroken == actualBroken)
        {
            return;
        }

        disagreements.Add(
            $"'{authoredCase.GetProperty("case").GetString()}' ({asCaptured}): the table says this value {(expectedBroken ? "breaks" : "satisfies")} the rule, this channel says the opposite.");
    }

    private static void AssertMatchesTable(JsonElement authoredCase, bool actualBroken)
    {
        var expectedBroken = authoredCase.GetProperty("expectedBroken").GetBoolean();

        Assert.True(
            expectedBroken == actualBroken,
            $"'{authoredCase.GetProperty("case").GetString()}': the table says this value {(expectedBroken ? "breaks" : "satisfies")} the rule, this channel says the opposite.");
    }
}
