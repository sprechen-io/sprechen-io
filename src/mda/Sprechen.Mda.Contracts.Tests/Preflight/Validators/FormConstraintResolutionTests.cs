using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests.Preflight.Validators;

public sealed class FormConstraintResolutionTests
{
    [Fact]
    public void Validate_MixedConstraintSources_PreservesDiagnosticOrderAndIds()
    {
        var result = FormContractPreflight.Validate(CreateMixedConstraintSources());

        Assert.False(result.Ok);
        Assert.Equal<PreflightIssue>(
            [
                new("E_ID_DUPLICATE", "Duplicate constraintId 'shared'.", "$.constraints[1].constraintId", "shared"),
                new("E_ID_DUPLICATE", "Duplicate constraintId 'shared'.", "$.fields[1].fieldConstraints[0].constraintId", "shared"),
                new("E_ID_DUPLICATE", "Duplicate constraintId 'shared'.", "$.variables[1].invariantConstraints[1].constraintId", "shared"),
                new("E_ID_DUPLICATE", "Duplicate constraintId 'Shared'.", "$.variables[1].invariantConstraints[2].constraintId", "Shared"),
                new("E_FEATURE_NOT_SUPPORTED", "Constraint must be a JSON object.", "$.variables[1].invariantConstraints[0]"),
                new("E_NULL_FORBIDDEN", "oneOf.values must not contain null.", "$.variables[1].invariantConstraints[2].values[1]"),
                new("E_FEATURE_NOT_SUPPORTED", "Unsupported constraint target kind 'FORM'.", "$.constraints[1].target.kind", "shared"),
                new("E_REF_MISSING", "Constraint target references missing variableId 'Name'.", "$.constraints[2].target.variableId", "Shared"),
                new("E_REF_MISSING", "Constraint target references missing fieldId 'missingField'.", "$.fields[1].fieldConstraints[0].target.fieldId", "shared"),
                new("E_REF_MISSING", "Constraint target references missing variableId ''.", "$.fields[1].fieldConstraints[1].target.variableId", "fieldRequired"),
                new("E_FEATURE_NOT_SUPPORTED", "Constraint must be a JSON object.", "$.variables[1].invariantConstraints[0]"),
                new("E_REF_MISSING", "Constraint references missing fieldId 'NameField'.", "$.variables[1].invariantConstraints[1].target.fieldId", "NameField"),
                new("E_NULL_FORBIDDEN", "oneOf.values must not contain null.", "$.variables[1].invariantConstraints[2].values[1]"),
                new("E_LOCALIZATION_MISSING", "Missing localization for language 'de' in variable 'other' invariant constraint message.", "$.variables[1].invariantConstraints[0].message", "other")
            ],
            result.Errors);
        Assert.Equal<PreflightIssue>(
            [
                new("W_CROSS_FIELD_FORM_TARGET",
                    "Cross-field constraint kind 'CompareVariables' targets the whole form (constraintId 'shared'); anchor it on a field or variable so error focus targets a concrete field.",
                    "$.constraints[1].target.kind", "shared"),
                new("W_EXPR_VAR_UNKNOWN", "Expression references unknown variableId 'missing'.", "$.constraints[2].when.variableId", "missing"),
                new("W_EXPR_VAR_UNKNOWN", "Expression references unknown variableId 'otherMissing'.", "$.variables[1].invariantConstraints[1].when.variableId", "otherMissing")
            ],
            result.Warnings);
    }

    [Fact]
    public void Validate_JsonMetadataBoundaries_PreservesOptionalAndInvalidTargets()
    {
        var result = FormContractPreflight.Validate(CreateJsonMetadataBoundaries());

        Assert.False(result.Ok);
        Assert.Equal<PreflightIssue>(
            [
                new("E_REF_MISSING", "Constraint target references missing fieldId ''.", "$.constraints[0].target.fieldId", "required"),
                new("E_FEATURE_NOT_SUPPORTED", "Unsupported constraint target kind '<missing>'.", "$.variables[0].invariantConstraints[3].target.kind"),
                new("E_REF_MISSING", "Constraint references missing fieldId ''.", "$.variables[0].invariantConstraints[4].target.fieldId"),
                new("E_REF_MISSING", "Constraint references missing variableId ''.", "$.variables[0].invariantConstraints[5].target.variableId", ""),
                new("E_REF_MISSING", "Constraint references missing variableId '  '.", "$.variables[0].invariantConstraints[6].target.variableId", "  "),
                new("E_REF_MISSING", "Constraint references missing variableId ' name '.", "$.variables[0].invariantConstraints[7].target.variableId", " name ")
            ],
            result.Errors);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void Validate_KnownTargetsAcrossConstraintSources_IsValid()
    {
        var result = FormContractPreflight.Validate(CreateKnownTargets());

        Assert.True(result.Ok);
        Assert.Empty(result.Errors);
        Assert.Empty(result.Warnings);
    }

    internal static FormContract CreateMixedConstraintSources()
    {
        var contract = CreateStrictNameContract();
        contract.Constraints =
        [
            CreateRequired("shared", new() { Kind = "field", FieldId = FieldId.From("nameField") }),
            new ConstraintDefinition
            {
                ConstraintId = "shared",
                Kind = ConstraintKind.CompareVariables,
                Target = new() { Kind = "FORM" },
                Message = new LocalizedText { ["de"] = "Vergleich" }
            },
            CreateRequired("Shared", new() { Kind = "variable", VariableId = VariableId.From("Name") })
        ];
        contract.Constraints[2].When = ParseJsonElement("""{"kind":"isSet","variableId":"missing"}""");
        contract.Variables.Add(new VariableDefinition
        {
            VariableId = VariableId.From("other"),
            Name = "Other",
            ValueType = ParseJsonElement("""{"kind":"string"}"""),
            InvariantConstraints = ParseJsonElement("""
                [
                    17,
                    {"constraintId":"shared","kind":"required","target":{"kind":"field","fieldId":"NameField"},
                     "when":{"kind":"isSet","variableId":"otherMissing"},"message":{"de":"Pflichtfeld"}},
                    {"constraintId":"Shared","kind":"oneOf","target":{"kind":"variable","variableId":"name"},
                     "values":["A",null],"message":{"de":"Auswahl"}}
                ]
                """).EnumerateArray().ToList()
        });
        var fieldId = FieldId.From("otherField");
        contract.Fields.Add(new FieldDefinition
        {
            FieldId = fieldId,
            VariableId = VariableId.From("other"),
            Label = new LocalizedText { ["de"] = "Other" },
            Editability = FieldEditability.UserEditable,
            FieldConstraints =
            [
                CreateRequired("shared", new() { Kind = "field", FieldId = FieldId.From("missingField") }),
                CreateRequired("fieldRequired", new() { Kind = "variable" })
            ]
        });
        contract.FieldGroups[0].Members.Add(new FieldGroupMember { Kind = "field", FieldId = fieldId });
        return contract;
    }

    internal static FormContract CreateJsonMetadataBoundaries()
    {
        var contract = CreateStrictNameContract();
        contract.Constraints = [CreateRequired("required", new() { Kind = "field" })];
        contract.Variables[0].InvariantConstraints = ParseJsonElement("""
            [
                {"kind":"required","message":{"de":"Pflichtfeld"}},
                {"constraintId":42,"kind":"required","target":null,"message":{"de":"Pflichtfeld"}},
                {"constraintId":42,"kind":"required","target":[],"message":{"de":"Pflichtfeld"}},
                {"constraintId":"","kind":"required","target":{},"message":{"de":"Pflichtfeld"}},
                {"constraintId":"","kind":"required","target":{"kind":"field","fieldId":42},"message":{"de":"Pflichtfeld"}},
                {"constraintId":"  ","kind":"required","target":{"kind":"variable","variableId":""},"message":{"de":"Pflichtfeld"}},
                {"constraintId":"  ","kind":"required","target":{"kind":"variable","variableId":"  "},"message":{"de":"Pflichtfeld"}},
                {"kind":"required","target":{"kind":"variable","variableId":" name "},"message":{"de":"Pflichtfeld"}}
            ]
            """).EnumerateArray().ToList();
        return contract;
    }

    internal static FormContract CreateKnownTargets()
    {
        var contract = CreateStrictNameContract();
        contract.Constraints =
        [
            CreateRequired("required", new() { Kind = "form" }),
            CreateRequired("Required", new() { Kind = "variable", VariableId = VariableId.From("name") })
        ];
        contract.Fields[0].FieldConstraints =
        [
            CreateRequired("requiredField", new() { Kind = "field", FieldId = FieldId.From("nameField") })
        ];
        contract.Variables[0].InvariantConstraints = ParseJsonElement("""
            [
                {"constraintId":"invariantForm","kind":"required","target":{"kind":"form"},"message":{"de":"Pflichtfeld"}},
                {"constraintId":"invariantVariable","kind":"required","target":{"kind":"variable","variableId":"name"},"message":{"de":"Pflichtfeld"}},
                {"constraintId":"invariantField","kind":"required","target":{"kind":"field","fieldId":"nameField"},"message":{"de":"Pflichtfeld"}}
            ]
            """).EnumerateArray().ToList();
        return contract;
    }

    private static ConstraintDefinition CreateRequired(string id, ConstraintTargetRef target) => new()
    {
        ConstraintId = id,
        Kind = ConstraintKind.Required,
        Target = target,
        Message = new LocalizedText { ["de"] = "Pflichtfeld" }
    };
}
