using System.Text.Json;
using Sprechen.Mda.Contracts.V1;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class AdditionalFieldProposalTestContract
{
    internal static FormContract CreateContract(
        FieldEditability cityEditability = FieldEditability.UserEditable,
        bool constrainCity = false,
        bool protectCityReadback = false,
        bool addNonConvergingRule = false)
    {
        var stringValueType = JsonDocument.Parse("{\"kind\":\"string\"}").RootElement;
        var booleanValueType = JsonDocument.Parse("{\"kind\":\"boolean\"}").RootElement;

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("additionalField"),
            Rules = addNonConvergingRule
                ?
                [
                    new RuleDefinition
                    {
                        RuleId = "toggleFlag",
                        Scope = RuleScopes.OnValueChanged,
                        When = JsonDocument.Parse("{\"kind\":\"equals\",\"left\":{\"kind\":\"var\",\"variableId\":\"flag\"},\"right\":{\"kind\":\"const\",\"value\":true}}").RootElement,
                        Then = [JsonDocument.Parse("{\"kind\":\"setValue\",\"variableId\":\"flag\",\"value\":false}").RootElement],
                        Else = [JsonDocument.Parse("{\"kind\":\"setValue\",\"variableId\":\"flag\",\"value\":true}").RootElement]
                    }
                ]
                : [],
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables =
            [
                new VariableDefinition { VariableId = VariableId.From("name"), Name = "name", ValueType = stringValueType },
                new VariableDefinition
                {
                    VariableId = VariableId.From("city"),
                    Name = "city",
                    ValueType = stringValueType,
                    PrivacyClass = protectCityReadback ? PrivacyClass.Sensitive : null,
                    SensitiveDataPolicy = protectCityReadback
                        ? new SensitiveDataPolicy { ReadbackPolicy = SensitiveDataPolicyDefaults.ReadbackNever }
                        : null
                },
                new VariableDefinition { VariableId = VariableId.From("note"), Name = "note", ValueType = stringValueType },
                new VariableDefinition { VariableId = VariableId.From("flag"), Name = "flag", ValueType = booleanValueType }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("nameField"),
                    VariableId = VariableId.From("name"),
                    Label = new LocalizedText { ["de"] = "Name" },
                    Editability = FieldEditability.UserEditable
                },
                new FieldDefinition
                {
                    FieldId = FieldId.From("cityField"),
                    VariableId = VariableId.From("city"),
                    Label = new LocalizedText { ["de"] = "Stadt" },
                    Editability = cityEditability
                },
                new FieldDefinition
                {
                    FieldId = FieldId.From("noteField"),
                    VariableId = VariableId.From("note"),
                    Label = new LocalizedText { ["de"] = "Notiz" },
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members =
                    [
                        new FieldGroupMember { Kind = MemberKinds.Field, FieldId = FieldId.From("nameField") },
                        new FieldGroupMember { Kind = MemberKinds.Field, FieldId = FieldId.From("cityField") },
                        new FieldGroupMember { Kind = MemberKinds.Field, FieldId = FieldId.From("noteField") }
                    ]
                }
            ],
            Constraints = constrainCity
                ?
                [
                    new ConstraintDefinition
                    {
                        ConstraintId = "cityOneOf",
                        Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = FieldId.From("cityField") },
                        Severity = ConstraintSeverity.Error,
                        Code = "form.oneOf.invalid",
                        Message = new LocalizedText { ["de"] = "Diese Stadt ist nicht zulässig." },
                        Kind = ConstraintKind.OneOf,
                        AdditionalProperties = new Dictionary<string, JsonElement>
                        {
                            ["values"] = JsonDocument.Parse("[\"Hamburg\"]").RootElement
                        }
                    }
                ]
                : []
        };
    }
}
