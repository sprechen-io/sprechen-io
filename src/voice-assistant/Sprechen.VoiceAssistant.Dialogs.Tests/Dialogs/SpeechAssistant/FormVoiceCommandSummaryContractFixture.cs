using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandSummaryContractFixture
{
    internal static FormContract CreateTemporalSummaryContract()
    {
        var dateValueType = JsonDocument.Parse("""{"kind":"date"}""").RootElement;
        var booleanValueType = JsonDocument.Parse("""{"kind":"boolean"}""").RootElement;

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("form"),
            DisplayName = InAllLanguages("Formular"),
            SupportedLanguages = ["de", "en", "fr", "es", "it"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            EntryFieldGroupId = FieldGroupId.From("main"),
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("birthDate"),
                    Name = "birthDate",
                    ValueType = dateValueType
                },
                new VariableDefinition
                {
                    VariableId = VariableId.From("newsletter"),
                    Name = "newsletter",
                    ValueType = booleanValueType
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("birthDateField"),
                    VariableId = VariableId.From("birthDate"),
                    Label = InAllLanguages("Geburtsdatum"),
                    Editability = FieldEditability.UserEditable
                },
                new FieldDefinition
                {
                    FieldId = FieldId.From("newsletterField"),
                    VariableId = VariableId.From("newsletter"),
                    Label = InAllLanguages("Newsletter"),
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = InAllLanguages("Hauptteil"),
                    Members =
                    [
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("birthDateField") },
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("newsletterField") }
                    ]
                }
            ]
        };
    }

    // Gleiche Feldbezeichnungen in allen fünf Sprachen isolieren die Prüfung der lokalisierten Werte.
    private static LocalizedText InAllLanguages(string text)
        => new()
        {
            ["de"] = text,
            ["en"] = text,
            ["fr"] = text,
            ["es"] = text,
            ["it"] = text
        };

    internal static FormContract CreateSummaryContract()
    {
        var stringValueType = JsonDocument.Parse("""{"kind":"string"}""").RootElement;

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("form"),
            DisplayName = new LocalizedText { ["de"] = "Formular" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            EntryFieldGroupId = FieldGroupId.From("main"),
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("name"),
                    Name = "name",
                    ValueType = stringValueType
                },
                new VariableDefinition
                {
                    VariableId = VariableId.From("pin"),
                    Name = "pin",
                    ValueType = stringValueType,
                    SensitiveDataPolicy = new SensitiveDataPolicy
                    {
                        ReadbackPolicy = SensitiveDataPolicyDefaults.ReadbackNever
                    }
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
                },
                new FieldDefinition
                {
                    FieldId = FieldId.From("pinField"),
                    VariableId = VariableId.From("pin"),
                    Label = new LocalizedText { ["de"] = "PIN" },
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Hauptteil" },
                    Members =
                    [
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("nameField") },
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("pinField") }
                    ]
                }
            ],
            Projections = new ContractProjections
            {
                Voice = new VoiceProjection
                {
                    Hints = new VoiceHintsDefinition
                    {
                        Prompts =
                        [
                            new VoicePrompt
                            {
                                PromptId = FormDialogPromptIds.SummaryStoredValue,
                                Text = new LocalizedText
                                {
                                    ["de"] = "{{fieldLabel}}: aus Modell gespeichert."
                                }
                            }
                        ]
                    }
                }
            }
        };
    }
}
