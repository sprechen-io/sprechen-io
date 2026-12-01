using System.Collections.Immutable;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Speech.TestDoubles;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormDialogRuntimeContractFixture
{
    internal static IFormDialogRuntime CreateUnseededRuntime(FormContract contract) =>
        new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);

    internal static FormContract CreateSectionedContract(
        string applicationId,
        string formId,
        List<VariableDefinition> variables,
        List<FieldDefinition> fields,
        FieldGroupDefinition entryGroup,
        FieldGroupDefinition section) =>
        new()
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = applicationId,
            FormId = FormId.From(formId),
            SupportedLanguages = ["de"],
            EntryFieldGroupId = entryGroup.FieldGroupId,
            StrictLocalization = true,
            Variables = variables,
            Fields = fields,
            FieldGroups = [entryGroup, section]
        };

    internal static FieldGroupDefinition CreateEntryGroup(
        string groupId,
        string title,
        FieldId fieldId,
        FieldGroupId sectionId) =>
        new()
        {
            FieldGroupId = FieldGroupId.From(groupId),
            Title = new LocalizedText { ["de"] = title },
            Members =
            [
                new FieldGroupMember { Kind = MemberKinds.Field, FieldId = fieldId },
                new FieldGroupMember { Kind = MemberKinds.FieldGroup, FieldGroupId = sectionId }
            ]
        };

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

        var contract = GermanMainFormTestContract.Create(
            applicationId: "test",
            formId: FormId.From("required"),
            variables:
            [
                GermanFormTestBuilder.CreateVariable(VariableId.From("name"), "name", stringValueType)
            ],
            fields: [GermanFormTestBuilder.CreateField("nameField", "name", "Name", FieldEditability.UserEditable)],
            fieldGroups: [GermanFormTestBuilder.CreateGroup("main", "Main", "nameField")]);
        contract.Constraints =
        [
            CreateRequiredConstraint("nameRequired", "nameField", "Dieses Feld ist erforderlich.")
        ];
        return contract;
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
                        GermanFormTestBuilder.CreateFieldMember(gate.Id),
                        new FieldGroupMember { Kind = MemberKinds.FieldGroup, FieldGroupId = FieldGroupId.From(group.Id) }
                    ]
                },
                GermanFormTestBuilder.CreateGroup(group.Id, group.Title, entry.Id)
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
        GermanFormTestBuilder.CreateVariable(
            VariableId.From(variableId), variableId, JsonSerializer.SerializeToElement(new { kind }));

    private static FieldDefinition CreateField(ConditionalField field) =>
        GermanFormTestBuilder.CreateField(field.Id, field.VariableId, field.Label, FieldEditability.UserEditable);

    private sealed record ConditionalField(string VariableId, string Id, string Label);
}
