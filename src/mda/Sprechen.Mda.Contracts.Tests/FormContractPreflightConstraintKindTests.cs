using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Localization;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

public sealed class FormContractPreflightConstraintKindTests
{
    public static TheoryData<ConstraintDefinition> SupportedConstraintDefinitions => new()
    {
        CreateConstraint(ConstraintKind.Min, VariableTarget("age"),
            (ConstraintPropertyNames.Min, "18")),
        CreateConstraint(ConstraintKind.Max, VariableTarget("age"),
            (ConstraintPropertyNames.Max, "65")),
        CreateConstraint(ConstraintKind.Range, VariableTarget("age"),
            (ConstraintPropertyNames.Min, "18"),
            (ConstraintPropertyNames.Max, "65")),
        CreateConstraint(ConstraintKind.DateMin, VariableTarget("appointment"),
            (ConstraintPropertyNames.MinDate, "\"2026-04-01\"")),
        CreateConstraint(ConstraintKind.DateMax, VariableTarget("appointment"),
            (ConstraintPropertyNames.MaxDate, "\"2026-04-30\"")),
        CreateConstraint(ConstraintKind.DateRange, VariableTarget("appointment"),
            (ConstraintPropertyNames.MinDate, "\"2026-04-01\""),
            (ConstraintPropertyNames.MaxDate, "\"2026-04-30\"")),
        CreateConstraint(ConstraintKind.Equals, VariableTarget("age"),
            (ConstraintPropertyNames.Value, "42")),
        CreateConstraint(ConstraintKind.NotEquals, VariableTarget("age"),
            (ConstraintPropertyNames.Value, "42")),
        CreateConstraint(ConstraintKind.AllOrNone, new ConstraintTargetRef { Kind = TargetKinds.Form },
            (ConstraintPropertyNames.VariableIds, "[\"a\",\"b\",\"c\"]")),
        CreateConstraint(ConstraintKind.Compare, VariableTarget("age"),
            (ConstraintPropertyNames.Operator, "\"gte\""),
            (ConstraintPropertyNames.Value, "18")),
        CreateConstraint(ConstraintKind.CompareVariables, new ConstraintTargetRef { Kind = TargetKinds.Form },
            (ConstraintPropertyNames.LeftVariableId, "\"left\""),
            (ConstraintPropertyNames.RightVariableId, "\"right\""),
            (ConstraintPropertyNames.Operator, "\"gt\""))
    };

    [Theory]
    [MemberData(nameof(SupportedConstraintDefinitions))]
    public void Validate_WhenConstraintKindIsNewlySupported_DoesNotEmitFeatureNotSupported(ConstraintDefinition constraint)
    {
        var contract = CreateMinimalContractWithConstraint(constraint);

        var result = FormContractPreflight.Validate(contract);

        Assert.DoesNotContain(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorFeatureNotSupported
            && issue.Id == constraint.ConstraintId);
    }

    [Fact]
    public void Validate_WhenConstraintKindIsCustomConstraint_EmitsFeatureNotSupported()
    {
        var contract = CreateMinimalContractWithConstraint(
            CreateConstraint(ConstraintKind.CustomConstraint, new ConstraintTargetRef { Kind = TargetKinds.Form },
                (ConstraintPropertyNames.CustomConstraintName, "\"customRule\"")));

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorFeatureNotSupported
            && issue.Id == "test-constraint");
    }

    [Fact]
    public void Validate_WhenConstraintKindIsUnknownToken_ReportsFeatureNotSupported_WithoutThrowing()
    {
        // Das unbekannte JSON-Token wird als ConstraintKind.Unknown deserialisiert.
        // Die Vorprüfung soll es als Fehler melden, ohne die Deserialisierung abzubrechen.
        const string constraintJson = """
            {
                "constraintId": "test-constraint",
                "target": { "kind": "form" },
                "severity": "error",
                "code": "test.constraint",
                "message": { "de": "Constraint failed" },
                "kind": "totallyBogusKind"
            }
            """;

        var deserialized = DeserializeConstraint(constraintJson);
        Assert.Equal(ConstraintKind.Unknown, deserialized.Kind);

        var contract = CreateMinimalContractWithConstraint(deserialized);

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, issue =>
            issue.Code == PreflightCodes.ErrorFeatureNotSupported
            && issue.Id == "test-constraint"
            && issue.Path == "$.constraints[0].kind");
    }

    private static FormContract CreateMinimalContractWithConstraint(ConstraintDefinition constraint)
    {
        const string integer = """{"kind":"integer"}""";
        const string date = """{"kind":"date"}""";
        var contract = CreateSingleFieldContract("age", "age", integer, "ageField", "Alter");
        AddBoundField(contract, "appointmentField", "Termin", CreateVariable("appointment", "appointment", date));
        contract.Variables.AddRange(
        [
            CreateVariable("left", "left", integer),
            CreateVariable("right", "right", integer),
            CreateVariable("a", "a"),
            CreateVariable("b", "b"),
            CreateVariable("c", "c")
        ]);
        contract.Constraints = [constraint];
        return contract;
    }

    private static ConstraintTargetRef VariableTarget(string variableId) => new()
    {
        Kind = TargetKinds.Variable,
        VariableId = VariableId.From(variableId)
    };

    private static ConstraintDefinition CreateConstraint(
        ConstraintKind kind,
        ConstraintTargetRef target,
        params (string Name, string Json)[] properties)
    {
        return new ConstraintDefinition
        {
            ConstraintId = "test-constraint",
            Kind = kind,
            Target = target,
            Severity = ConstraintSeverity.Error,
            Code = "test.constraint",
            Message = new LocalizedText { ["de"] = "Constraint failed" },
            AdditionalProperties = properties.ToDictionary(
                property => property.Name,
                property => ParseJsonElement(property.Json))
        };
    }
}
