using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTests;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandCaptureRecoveryContracts
{
    internal static FormContract CreateTwoGroupEnumBoundaryContract()
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "boundary-form",
            FormId = FormId.From("boundary-form"),
            DisplayName = new LocalizedText { ["de"] = "Grenzformular" },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("root"),
            StrictLocalization = true,
            Variables =
            [
                CreateStringVariable("email"),
                CreateStringVariable("productCategory")
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("email"),
                    VariableId = VariableId.From("email"),
                    Label = new LocalizedText { ["de"] = "E-Mail" }
                },
                new FieldDefinition
                {
                    FieldId = FieldId.From("productCategory"),
                    VariableId = VariableId.From("productCategory"),
                    Label = new LocalizedText { ["de"] = "Produktkategorie" }
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("root"),
                    Title = new LocalizedText { ["de"] = "Gesamtformular" },
                    Members =
                    [
                        new FieldGroupMember { Kind = MemberKinds.FieldGroup, FieldGroupId = FieldGroupId.From("contact") },
                        new FieldGroupMember { Kind = MemberKinds.FieldGroup, FieldGroupId = FieldGroupId.From("order") }
                    ]
                },
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("contact"),
                    Title = new LocalizedText { ["de"] = "Kontakt" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("email") }]
                },
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("order"),
                    Title = new LocalizedText { ["de"] = "Bestellung" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("productCategory") }]
                }
            ],
            Constraints =
            [
                new ConstraintDefinition
                {
                    ConstraintId = "productCategoryOneOf",
                    Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = FieldId.From("productCategory") },
                    Severity = ConstraintSeverity.Error,
                    Code = "form.oneOf.invalid",
                    Message = new LocalizedText { ["de"] = "Diese Kategorie ist nicht zulässig." },
                    Kind = ConstraintKind.OneOf,
                    AdditionalProperties = new Dictionary<string, JsonElement>
                    {
                        ["values"] = JsonDocument.Parse("[\"buch\",\"film\"]").RootElement
                    }
                }
            ]
        };
    }
}
