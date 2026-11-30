using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Fields;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Variables;

namespace Sprechen.Forms.Tests.Services;

internal static class MdaFormContractDataClientTestDocuments
{
    public static FormContractDocument CreateContractDocument(string applicationId, string formId)
    {
        return new FormContractDocument
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = applicationId,
            FormId = FormId.From(formId),
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            EntryFieldGroupId = FieldGroupId.From("entry"),
            StrictLocalization = false,
            FieldDefinitions = new FieldDefinitionsReference
            {
                FieldDefinitionsId = "sample.shared.fields.profile",
                CatalogVersion = "1"
            },
            VariableDefinitions = new VariableDefinitionsReference
            {
                VariableDefinitionsId = "sample.shared.variables.profile",
                CatalogVersion = "1"
            },
            Variables =
            [
                new FormVariableBindingDefinition
                {
                    VariableId = VariableId.From("email"),
                    VariableDefinitionId = "sample.profile.contact-demo.emailVar"
                }
            ],
            Fields =
            [
                new FormFieldBindingDefinition
                {
                    FieldId = FieldId.From("email"),
                    VariableId = VariableId.From("email"),
                    FieldDefinitionId = "sample.profile.contact-demo.emailField"
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("entry"),
                    Title = new LocalizedText { ["de"] = "Kontakt" },
                    Members =
                    [
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("email") }
                    ]
                }
            ],
            Constraints =
            [
                new ConstraintDefinition
                {
                    ConstraintId = "required-email",
                    Target = new ConstraintTargetRef { Kind = "field", FieldId = FieldId.From("email") },
                    Severity = ConstraintSeverity.Error,
                    Code = "E_REQUIRED",
                    Message = new LocalizedText { ["de"] = "E-Mail ist erforderlich." },
                    Kind = ConstraintKind.Required
                }
            ]
        };
    }

    public static FormContractDocument CreateStrictContractDocument(string applicationId, string formId)
    {
        return new FormContractDocument
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = applicationId,
            FormId = FormId.From(formId),
            SupportedLanguages = ["de", "fr"],
            DefaultLanguage = "de",
            EntryFieldGroupId = FieldGroupId.From("entry"),
            StrictLocalization = true,
            FieldDefinitions = new FieldDefinitionsReference
            {
                FieldDefinitionsId = "sample.shared.fields.strict-profile",
                CatalogVersion = "1"
            },
            VariableDefinitions = new VariableDefinitionsReference
            {
                VariableDefinitionsId = "sample.shared.variables.strict-profile",
                CatalogVersion = "1"
            },
            Variables =
            [
                new FormVariableBindingDefinition
                {
                    VariableId = VariableId.From("name"),
                    VariableDefinitionId = "sample.profile.contact-demo.nameVar"
                }
            ],
            Fields =
            [
                new FormFieldBindingDefinition
                {
                    FieldId = FieldId.From("name"),
                    VariableId = VariableId.From("name"),
                    FieldDefinitionId = "sample.profile.contact-demo.nameField"
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("entry"),
                    Title = new LocalizedText { ["de"] = "Adressdaten", ["fr"] = "Coordonnees" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("name") }]
                }
            ]
        };
    }

    public static FieldDefinitions CreateFieldDefinitions(
        FormContractDocument contractDocument,
        LocalizedText label)
    {
        return new FieldDefinitions
        {
            SchemaVersion = "1",
            CatalogVersion = contractDocument.FieldDefinitions.CatalogVersion,
            FieldDefinitionsId = contractDocument.FieldDefinitions.FieldDefinitionsId,
            SupportedLanguages = [.. contractDocument.SupportedLanguages],
            DefaultLanguage = contractDocument.DefaultLanguage,
            StrictLocalization = contractDocument.StrictLocalization,
            Definitions =
            [
                new ReusableFieldDefinition
                {
                    FieldDefinitionId = contractDocument.Fields.Single().FieldDefinitionId,
                    Label = label,
                    Editability = FieldEditability.UserEditable
                }
            ]
        };
    }

    public static VariableDefinitions CreateVariableDefinitions(
        FormContractDocument contractDocument,
        string name,
        string valueTypeJson,
        LocalizedText? description = null)
    {
        return new VariableDefinitions
        {
            SchemaVersion = "1",
            CatalogVersion = contractDocument.VariableDefinitions.CatalogVersion,
            VariableDefinitionsId = contractDocument.VariableDefinitions.VariableDefinitionsId,
            SupportedLanguages = [.. contractDocument.SupportedLanguages],
            DefaultLanguage = contractDocument.DefaultLanguage,
            StrictLocalization = contractDocument.StrictLocalization,
            Definitions =
            [
                new ReusableVariableDefinition
                {
                    VariableDefinitionId = contractDocument.Variables.Single().VariableDefinitionId,
                    Name = name,
                    Description = description,
                    ValueType = ParseJsonElement(valueTypeJson)
                }
            ]
        };
    }

    public static JsonElement ParseJsonElement(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
