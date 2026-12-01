using System.Text.Json;
using Sprechen.Forms.Tests.TestDoubles;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Fields;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormVoice;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Variables;
using Sprechen.Tests.TestDoubles;
using static Sprechen.Tests.TestDoubles.ContractsApiClientTestFixture;

namespace Sprechen.Forms.Tests.Services;

internal static class MdaFormContractDataClientTestDocuments
{
    public static DelegateContractsHttpMessageHandler CreateContractHandler(
        FormContractDocument contractDocument,
        FieldDefinitions fieldCatalog,
        VariableDefinitions variableCatalog,
        FormVoiceProfile? formVoiceProfile = null)
    {
        return DelegateContractsHttpMessageHandler.ForFormContract(
            (_, _, _, _) => Task.FromResult<Stream>(SerializeToStream(contractDocument)),
            (_, _, _) => Task.FromResult<Stream>(SerializeToStream(fieldCatalog)),
            (_, _, _) => Task.FromResult<Stream>(SerializeToStream(variableCatalog)),
            formVoiceProfile is null
                ? null
                : (_, _, _) => Task.FromResult<Stream>(SerializeToStream(formVoiceProfile)));
    }

    public static FormContractDocument CreateContractDocument(string applicationId, string formId)
    {
        var document = CreateSingleFieldContractDocument(
            applicationId, formId, "email", new LocalizedText { ["de"] = "Kontakt" });
        document.Constraints = [ContactProfileTestData.CreateRequiredEmailConstraint()];
        return document;
    }

    public static FormContractDocument CreateStrictContractDocument(string applicationId, string formId)
    {
        var document = CreateSingleFieldContractDocument(
            applicationId, formId, "name", new LocalizedText { ["de"] = "Adressdaten", ["fr"] = "Coordonnees" });
        document.SupportedLanguages = ["de", "fr"];
        document.StrictLocalization = true;
        document.FieldDefinitions.FieldDefinitionsId = "sample.shared.fields.strict-profile";
        document.VariableDefinitions.VariableDefinitionsId = "sample.shared.variables.strict-profile";
        return document;
    }

    private static FormContractDocument CreateSingleFieldContractDocument(
        string applicationId,
        string formId,
        string bindingId,
        LocalizedText groupTitle)
    {
        var fieldId = FieldId.From(bindingId);
        var variableId = VariableId.From(bindingId);
        var entryGroupId = FieldGroupId.From("entry");

        return new FormContractDocument
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = applicationId,
            FormId = FormId.From(formId),
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            EntryFieldGroupId = entryGroupId,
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
                    VariableId = variableId,
                    VariableDefinitionId = $"sample.profile.contact-demo.{bindingId}Var"
                }
            ],
            Fields =
            [
                new FormFieldBindingDefinition
                {
                    FieldId = fieldId,
                    VariableId = variableId,
                    FieldDefinitionId = $"sample.profile.contact-demo.{bindingId}Field"
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = entryGroupId,
                    Title = groupTitle,
                    Members = [new FieldGroupMember { Kind = "field", FieldId = fieldId }]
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

    public static (FieldDefinitions Fields, VariableDefinitions Variables) CreateEmailCatalogs(
        FormContractDocument contractDocument) =>
        (CreateFieldDefinitions(contractDocument, label: new LocalizedText { ["de"] = "E-Mail" }),
         CreateVariableDefinitions(
             contractDocument,
             name: "email",
             valueTypeJson: """{"kind":"string","formatHint":"email"}"""));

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
