using Sprechen.Mda.Contracts.V1;
using Sprechen.Speech.TestDoubles;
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
                GermanFormTestBuilder.CreateField(firstGroup.FieldId, firstGroup.FieldId, firstGroup.FieldLabel),
                GermanFormTestBuilder.CreateField(secondGroup.FieldId, secondGroup.FieldId, secondGroup.FieldLabel)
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
                GermanFormTestBuilder.CreateGroup(firstGroup.Id, firstGroup.Title, firstGroup.FieldId),
                GermanFormTestBuilder.CreateGroup(secondGroup.Id, secondGroup.Title, secondGroup.FieldId)
            ],
            Constraints = [createSecondFieldConstraint(FieldId.From(secondGroup.FieldId))]
        };
    }
}
