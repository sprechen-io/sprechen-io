using System.Collections.Immutable;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;
using Xunit;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormContractRuleTableScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormContractRuleEvaluationTableTests))]
public sealed class FormContractRuleErrorConditionTests
{
    [Fact]
    public void UnreadableBound_IsReportedAsABrokenContract()
    {
        using var table = LoadTable();

        // Alle nicht gemeldeten ungültigen Grenzen sammeln, damit mehrere betroffene Regelarten sichtbar bleiben.
        var dropped = new List<string>();
        foreach (var authoredCase in table.RootElement.GetProperty("unreadableBoundCases").EnumerateArray())
        {
            try
            {
                var actualBroken = IsBroken(authoredCase, BoundedConstraint(authoredCase));
                dropped.Add(
                    $"'{authoredCase.GetProperty("case").GetString()}': this channel answered the rule {(actualBroken ? "broken" : "satisfied")} instead of reporting the contract.");
            }
            catch (FormConstraintAuthoringException)
            {
            }
        }

        Assert.True(dropped.Count == 0, string.Join(Environment.NewLine, dropped));
    }

    [Fact]
    public void ValueTypeStatedRule_CarriesAnUnreadableBoundThroughToTheContractReport()
    {
        using var table = LoadTable();

        // Abgeleitete Regeln müssen ihre Grenzen unverändert weiterreichen. Mindestens eine
        // unlesbare Grenze aus der Tabelle muss deshalb als Vertragsfehler gemeldet werden.
        var refused = 0;
        foreach (var authoredCase in table.RootElement.GetProperty("valueTypeStatedRuleCases").EnumerateArray())
        {
            foreach (var derived in FormValueTypeStatedRules.From(VariableWithValueType(authoredCase.GetProperty("valueType"))))
            {
                try
                {
                    IsBroken(WholeNumberCapture, derived);
                }
                catch (FormConstraintAuthoringException)
                {
                    refused++;
                }
            }
        }

        Assert.True(refused > 0, "No authored value type states a bound nobody can read, so a channel that dropped one while deriving would stay green.");
    }

    // Die Ableitungsfälle haben keinen eigenen Eingabewert. Für ihre Grenzen wird ein
    // gültiger ganzzahliger Testwert verwendet.
    private static readonly JsonElement WholeNumberCapture =
        JsonSerializer.SerializeToElement(new { value = "20", valueTypeKind = ValueTypeKinds.Integer });

    [Fact]
    public void BlockingRules_AreExactlyTheOnesTheOtherChannelMayCarryInItsSurface()
    {
        using var table = LoadTable();

        // Prüft die blockierenden Regeln anhand ihres Schweregrads. Die laut Tabelle im HTML
        // enthaltenen Regeln müssen zu dieser Menge gehören. Der Test verwendet die Solltabelle,
        // nicht das tatsächlich gerenderte HTML.
        var disagreements = new List<string>();
        foreach (var authoredCase in table.RootElement.GetProperty("enforcedRuleProjectionCases").EnumerateArray())
        {
            var caseName = authoredCase.GetProperty("case").GetString();
            var statedRules = authoredCase.GetProperty("statedRules").EnumerateArray().ToList();
            var violations = statedRules
                .Select(rule => new FormConstraintViolation(
                    "target",
                    rule.GetProperty("constraintId").GetString()!,
                    rule.GetProperty("severity").GetString()!,
                    "form.target.invalid",
                    string.Empty,
                    null,
                    ConstraintScopes.Field,
                    null))
                .ToImmutableArray();

            var blocking = new FormErrorViolationFilter()
                .Filter(violations)
                .Select(violation => violation.ConstraintId)
                .ToHashSet(StringComparer.Ordinal);

            var authoredBlocking = statedRules
                .Where(rule => rule.GetProperty("severity").GetString() == SeverityLevels.Error)
                .Select(rule => rule.GetProperty("constraintId").GetString()!)
                .ToHashSet(StringComparer.Ordinal);

            if (!blocking.SetEquals(authoredBlocking))
            {
                disagreements.Add($"'{caseName}': the table states '{string.Join(", ", authoredBlocking.Order(StringComparer.Ordinal))}' as the blocking rules, this channel blocks on '{string.Join(", ", blocking.Order(StringComparer.Ordinal))}'.");
            }

            foreach (var carried in authoredCase.GetProperty("expectedCarried").EnumerateArray())
            {
                var constraintId = carried.GetProperty("constraintId").GetString()!;
                if (!blocking.Contains(constraintId))
                {
                    disagreements.Add($"'{caseName}': the table has the other channel carry '{constraintId}' in its surface, and this channel does not block on that rule at all.");
                }
            }
        }

        Assert.True(disagreements.Count == 0, string.Join(Environment.NewLine, disagreements));
    }
}
