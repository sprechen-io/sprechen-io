using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormDialogRuntimeContractFixture
{
    internal static FormContract CreateVisibilityContract() =>
        CreateConditionalGroupContract(
            new("shippingDifferent", "shippingDifferentField", "Lieferadresse anders?"),
            new("shippingStreet", "shippingStreetField", "Stra\u00dfe"),
            ("shipping", "Lieferung"),
            "toggleShippingSection",
            visibleWhen: false);

    internal static FormContract CreateFollowUpVisibilityContract() =>
        CreateConditionalGroupContract(
            new("wantsFollowUp", "wantsFollowUpField", "Angaben machen?"),
            new("followUp", "followUpField", "Angabe"),
            ("followUp", "Angaben"),
            "toggleFollowUp",
            visibleWhen: true);

    internal static FormContract CreateRequiredContract()
    {
        var stringValueType = JsonDocument.Parse("{\"kind\":\"string\"}").RootElement;

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "test",
            FormId = FormId.From("required"),
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("name"),
                    Name = "name",
                    ValueType = stringValueType
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("nameField"),
                    VariableId = VariableId.From("name"),
                    Label = new LocalizedText { ["de"] = "Name" },
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("nameField") }]
                }
            ],
            Constraints =
            [
                CreateRequiredConstraint("nameRequired", "nameField", "Dieses Feld ist erforderlich.")
            ]
        };
    }

    internal static ConstraintDefinition CreateRequiredConstraint(string constraintId, string fieldId, string message) =>
        new()
        {
            ConstraintId = constraintId,
            Target = new ConstraintTargetRef { Kind = "field", FieldId = FieldId.From(fieldId) },
            Severity = ConstraintSeverity.Error,
            Code = "form.required",
            Message = new LocalizedText { ["de"] = message },
            Kind = ConstraintKind.Required
        };

    private static FormContract CreateConditionalGroupContract(
        ConditionalField gate,
        ConditionalField entry,
        (string Id, string Title) group,
        string ruleId,
        bool visibleWhen)
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "test",
            FormId = FormId.From("test"),
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("root"),
            StrictLocalization = true,
            Variables = [CreateVariable(gate.VariableId, "boolean"), CreateVariable(entry.VariableId, "string")],
            Fields = [CreateField(gate), CreateField(entry)],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("root"),
                    Title = new LocalizedText { ["de"] = "Root" },
                    Members =
                    [
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From(gate.Id) },
                        new FieldGroupMember { Kind = MemberKinds.FieldGroup, FieldGroupId = FieldGroupId.From(group.Id) }
                    ]
                },
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From(group.Id),
                    Title = new LocalizedText { ["de"] = group.Title },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From(entry.Id) }]
                }
            ],
            Rules = [CreateVisibilityRule(ruleId, gate.VariableId, group.Id, visibleWhen)]
        };
    }

    private static RuleDefinition CreateVisibilityRule(string ruleId, string variableId, string groupId, bool visibleWhen) =>
        new()
        {
            RuleId = ruleId,
            Scope = "onValueChanged",
            When = JsonSerializer.SerializeToElement(new
            {
                kind = "equals",
                left = new { kind = "var", variableId },
                right = new { kind = "const", value = visibleWhen }
            }),
            Then = [CreateSetVisibleAction(groupId, visibleWhen)],
            Else = [CreateSetVisibleAction(groupId, !visibleWhen)]
        };

    private static JsonElement CreateSetVisibleAction(string groupId, bool value) =>
        JsonSerializer.SerializeToElement(new
        {
            kind = "setVisible",
            target = new { kind = "fieldGroup", fieldGroupId = groupId },
            value
        });

    private static VariableDefinition CreateVariable(string variableId, string kind) =>
        new()
        {
            VariableId = VariableId.From(variableId),
            Name = variableId,
            ValueType = JsonSerializer.SerializeToElement(new { kind })
        };

    private static FieldDefinition CreateField(ConditionalField field) =>
        new()
        {
            FieldId = FieldId.From(field.Id),
            VariableId = VariableId.From(field.VariableId),
            Label = new LocalizedText { ["de"] = field.Label },
            Editability = FieldEditability.UserEditable
        };

    private sealed record ConditionalField(string VariableId, string Id, string Label);
}
