using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormContractTestValues;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandNavigationTestData
{
    internal static FormsCatalog CreateSharedVariablesCatalog()
    {
        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            GeneratedAt = "2026-01-01T00:00:00Z",
            Applications =
            [
                new ApplicationDescriptor
                {
                    ApplicationId = "sample.multi",
                    DisplayName = new LocalizedText { ["de"] = "Multi" },
                    Description = new LocalizedText { ["de"] = "Multi" },
                    SupportedLanguages = ["de"],
                    DefaultLanguage = "de",
                    Forms =
                    [
                        new FormDescriptor
                        {
                            FormId = FormId.From("part1"),
                            DisplayName = new LocalizedText { ["de"] = "Teil 1" },
                            Description = new LocalizedText { ["de"] = "Teil 1" },
                            LatestContractVersion = "1",
                            AvailableContractVersions = ["1"]
                        },
                        new FormDescriptor
                        {
                            FormId = FormId.From("part2"),
                            DisplayName = new LocalizedText { ["de"] = "Teil 2" },
                            Description = new LocalizedText { ["de"] = "Teil 2" },
                            LatestContractVersion = "1",
                            AvailableContractVersions = ["1"],
                            PrerequisiteForms = ["part1"],
                            SharedVariables = ["email"]
                        }
                    ]
                }
            ]
        };
    }

    internal static FormContract CreateSharedVariablesTargetContract()
    {
        var valueType = CreateValueType("string");

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "sample.multi",
            FormId = FormId.From("part2"),
            DisplayName = new LocalizedText { ["de"] = "Teil 2" },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("email"),
                    Name = "email",
                    ValueType = valueType
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("email"),
                    VariableId = VariableId.From("email"),
                    Label = new LocalizedText { ["de"] = "E-Mail" }
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("email") }]
                }
            ],
            Constraints =
            [
                new ConstraintDefinition
                {
                    ConstraintId = "email_required",
                    Target = new ConstraintTargetRef { Kind = "field", FieldId = FieldId.From("email") },
                    Severity = ConstraintSeverity.Error,
                    Code = "form.required",
                    Message = new LocalizedText { ["de"] = "E-Mail ist erforderlich." },
                    Kind = ConstraintKind.Required
                }
            ]
        };
    }

    // Zwei aufeinanderfolgende Gruppen mit einer Auswahlbedingung im zweiten Feld machen den Erhalt über die Gruppengrenze prüfbar.
    internal static FormContract CreateDiscoveryDemoContract()
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "discovery-demo",
            FormId = FormId.From("discovery-demo"),
            DisplayName = new LocalizedText { ["de"] = "Discovery Demo" },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("root"),
            StrictLocalization = true,
            Variables =
            [
                CreateStringVariable("parkingNote"),
                CreateStringVariable("email")
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("parkingNote"),
                    VariableId = VariableId.From("parkingNote"),
                    Label = new LocalizedText { ["de"] = "Parkhinweis" }
                },
                new FieldDefinition
                {
                    FieldId = FieldId.From("email"),
                    VariableId = VariableId.From("email"),
                    Label = new LocalizedText { ["de"] = "E-Mail" }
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
                        new FieldGroupMember { Kind = MemberKinds.FieldGroup, FieldGroupId = FieldGroupId.From("notes") },
                        new FieldGroupMember { Kind = MemberKinds.FieldGroup, FieldGroupId = FieldGroupId.From("contact") }
                    ]
                },
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("notes"),
                    Title = new LocalizedText { ["de"] = "Notizen" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("parkingNote") }]
                },
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("contact"),
                    Title = new LocalizedText { ["de"] = "Kontakt" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("email") }]
                }
            ],
            Constraints =
            [
                new ConstraintDefinition
                {
                    ConstraintId = "emailRequired",
                    Target = new ConstraintTargetRef
                    {
                        Kind = TargetKinds.Field,
                        FieldId = FieldId.From("email")
                    },
                    Severity = ConstraintSeverity.Error,
                    Code = "form.required",
                    Kind = ConstraintKind.Required,
                    Message = new LocalizedText { ["de"] = "Die E-Mail ist erforderlich." }
                }
            ]
        };
    }
}
