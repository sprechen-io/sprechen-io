using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormContractTestValues;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class ShortFormDialogTestData
{
    internal static FormsCatalog CreateFormsCatalog()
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
                    ApplicationId = "short-form",
                    DisplayName = new LocalizedText { ["de"] = "Kurzformular" },
                    Description = new LocalizedText { ["de"] = "Kurzformular" },
                    SupportedLanguages = ["de"],
                    DefaultLanguage = "de",
                    Forms =
                    [
                        new FormDescriptor
                        {
                            FormId = FormId.From("short-form"),
                            DisplayName = new LocalizedText { ["de"] = "Kurzformular" },
                            Description = new LocalizedText { ["de"] = "Kurzformular" },
                            LatestContractVersion = "1",
                            AvailableContractVersions = ["1"]
                        }
                    ]
                }
            ]
        };
    }

    internal static FormContract CreateShortFormContract()
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "short-form",
            FormId = FormId.From("short-form"),
            DisplayName = new LocalizedText { ["de"] = "Kurzformular" },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("contact"),
            StrictLocalization = true,
            Variables =
            [
                CreateStringVariable("firstName"),
                CreateStringVariable("lastName"),
                CreateStringVariable("email"),
                CreateStringVariable("emailConfirm")
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("firstName"),
                    VariableId = VariableId.From("firstName"),
                    Label = new LocalizedText { ["de"] = "Vorname" }
                },
                new FieldDefinition
                {
                    FieldId = FieldId.From("lastName"),
                    VariableId = VariableId.From("lastName"),
                    Label = new LocalizedText { ["de"] = "Nachname" }
                },
                new FieldDefinition
                {
                    FieldId = FieldId.From("email"),
                    VariableId = VariableId.From("email"),
                    Label = new LocalizedText { ["de"] = "E-Mail" }
                },
                new FieldDefinition
                {
                    FieldId = FieldId.From("emailConfirm"),
                    VariableId = VariableId.From("emailConfirm"),
                    Label = new LocalizedText { ["de"] = "E-Mail wiederholen" }
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("contact"),
                    Title = new LocalizedText { ["de"] = "Kontakt" },
                    Members =
                    [
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("firstName") },
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("lastName") },
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("email") },
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("emailConfirm") }
                    ]
                }
            ]
        };
    }
}
