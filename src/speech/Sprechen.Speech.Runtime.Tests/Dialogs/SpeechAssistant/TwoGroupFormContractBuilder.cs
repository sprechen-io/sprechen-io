using Sprechen.Mda.Contracts.V1;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormContractTestValues;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class TwoGroupFormContractBuilder
{
    internal static FormContract Create(
        string formId,
        string displayName,
        (string Id, string Title, string FieldId, string FieldLabel) firstGroup,
        (string Id, string Title, string FieldId, string FieldLabel) secondGroup,
        Func<FieldId, ConstraintDefinition> createSecondFieldConstraint)
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = formId,
            FormId = FormId.From(formId),
            DisplayName = new LocalizedText { ["de"] = displayName },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("root"),
            StrictLocalization = true,
            Variables = [CreateStringVariable(firstGroup.FieldId), CreateStringVariable(secondGroup.FieldId)],
            Fields =
            [
                CreateField(firstGroup.FieldId, firstGroup.FieldLabel),
                CreateField(secondGroup.FieldId, secondGroup.FieldLabel)
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("root"),
                    Title = new LocalizedText { ["de"] = "Gesamtformular" },
                    Members =
                    [
                        new FieldGroupMember { Kind = MemberKinds.FieldGroup, FieldGroupId = FieldGroupId.From(firstGroup.Id) },
                        new FieldGroupMember { Kind = MemberKinds.FieldGroup, FieldGroupId = FieldGroupId.From(secondGroup.Id) }
                    ]
                },
                CreateSingleFieldGroup(firstGroup.Id, firstGroup.Title, firstGroup.FieldId),
                CreateSingleFieldGroup(secondGroup.Id, secondGroup.Title, secondGroup.FieldId)
            ],
            Constraints = [createSecondFieldConstraint(FieldId.From(secondGroup.FieldId))]
        };
    }

    private static FieldDefinition CreateField(string fieldId, string label)
        => new()
        {
            FieldId = FieldId.From(fieldId),
            VariableId = VariableId.From(fieldId),
            Label = new LocalizedText { ["de"] = label }
        };

    private static FieldGroupDefinition CreateSingleFieldGroup(string groupId, string title, string fieldId)
        => new()
        {
            FieldGroupId = FieldGroupId.From(groupId),
            Title = new LocalizedText { ["de"] = title },
            Members = [new FieldGroupMember { Kind = MemberKinds.Field, FieldId = FieldId.From(fieldId) }]
        };
}
