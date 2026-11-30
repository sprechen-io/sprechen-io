using System.Text;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Fields;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormVoice;
using Sprechen.Mda.Contracts.V1.Variables;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Speech.Runtime.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal sealed class MdaFormContractResponses
{
    public const string VoiceProfilePath = "/contracts/form-voice-profiles/app.form.voice.default/1.0.0";

    private MdaFormContractResponses(FormContractDocument document)
    {
        ContractPath = $"/contracts/app/form/{document.ContractVersion}";
        FieldCatalogPath = $"/contracts/field-definitions/{document.FieldDefinitions.FieldDefinitionsId}/{document.FieldDefinitions.CatalogVersion}";
        VariableCatalogPath = $"/contracts/variable-definitions/{document.VariableDefinitions.VariableDefinitionsId}/{document.VariableDefinitions.CatalogVersion}";
        FieldDefinitionId = document.Fields.Single().FieldDefinitionId;
    }

    public string ContractPath { get; }
    public string FieldCatalogPath { get; }
    public string VariableCatalogPath { get; }
    public string FieldDefinitionId { get; }

    public static MdaFormContractResponses Register(MappedContractsHttpMessageHandler handler, string contractVersion)
        => Register(handler, CreateValidFormContractDocument(contractVersion));

    public static void RegisterWithVoiceProfile(MappedContractsHttpMessageHandler handler)
    {
        var document = CreateValidFormContractDocument("1.0.0");
        document.Projections = new ContractProjectionsDocument
        {
            Voice = new VoiceProjectionDocument
            {
                FormVoiceProfile = new FormVoiceProfileReference
                {
                    FormVoiceProfileId = "app.form.voice.default",
                    ProfileVersion = "1.0.0"
                }
            }
        };

        var formVoiceProfile = new FormVoiceProfile
        {
            SchemaVersion = "1",
            ProfileVersion = "1.0.0",
            FormVoiceProfileId = "app.form.voice.default",
            AllowBargeIn = true,
            NoInputTimeoutMs = 7000,
            SpeechRate = 1.2
        };

        Register(handler, document);
        handler.Add(VoiceProfilePath, () => SerializeToStream(formVoiceProfile));
    }

    private static MdaFormContractResponses Register(
        MappedContractsHttpMessageHandler handler,
        FormContractDocument document)
    {
        var responses = new MdaFormContractResponses(document);
        var fieldCatalog = CreateFieldDefinitions(
            fieldDefinitionsId: document.FieldDefinitions.FieldDefinitionsId,
            catalogVersion: document.FieldDefinitions.CatalogVersion,
            fieldDefinitionId: responses.FieldDefinitionId);
        var variableCatalog = CreateVariableDefinitions(
            variableDefinitionsId: document.VariableDefinitions.VariableDefinitionsId,
            catalogVersion: document.VariableDefinitions.CatalogVersion,
            variableDefinitionId: document.Variables.Single().VariableDefinitionId);

        handler.Add(responses.ContractPath, () => SerializeToStream(document));
        handler.Add(responses.FieldCatalogPath, () => SerializeToStream(fieldCatalog));
        handler.Add(responses.VariableCatalogPath, () => SerializeToStream(variableCatalog));
        return responses;
    }

    private static FormContractDocument CreateValidFormContractDocument(string contractVersion)
    {
        return new FormContractDocument
        {
            SchemaVersion = "1",
            ContractVersion = contractVersion,
            ApplicationId = "app",
            FormId = FormId.From("form"),
            DisplayName = new LocalizedText { ["de"] = "Form" },
            Description = new LocalizedText { ["de"] = "Form" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            EntryFieldGroupId = FieldGroupId.From("start"),
            StrictLocalization = false,
            FieldDefinitions = new FieldDefinitionsReference
            {
                FieldDefinitionsId = $"app.form.fields.{contractVersion.Replace('.', '-')}",
                CatalogVersion = contractVersion
            },
            VariableDefinitions = new VariableDefinitionsReference
            {
                VariableDefinitionsId = $"app.form.variables.{contractVersion.Replace('.', '-')}",
                CatalogVersion = contractVersion
            },
            Variables =
            [
                new FormVariableBindingDefinition
                {
                    VariableId = VariableId.From("value"),
                    VariableDefinitionId = $"app.form.variables.{contractVersion.Replace('.', '-')}.value"
                }
            ],
            Fields =
            [
                new FormFieldBindingDefinition
                {
                    FieldId = FieldId.From("valueField"),
                    VariableId = VariableId.From("value"),
                    FieldDefinitionId = $"app.form.fields.{contractVersion.Replace('.', '-')}.valueField"
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("start"),
                    Title = new LocalizedText { ["de"] = "Start" },
                    Members =
                    [
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("valueField") }
                    ]
                }
            ]
        };
    }

    private static FieldDefinitions CreateFieldDefinitions(string fieldDefinitionsId, string catalogVersion, string fieldDefinitionId)
    {
        return new FieldDefinitions
        {
            SchemaVersion = "1",
            CatalogVersion = catalogVersion,
            FieldDefinitionsId = fieldDefinitionsId,
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = false,
            Definitions =
            [
                new ReusableFieldDefinition
                {
                    FieldDefinitionId = fieldDefinitionId,
                    Label = new LocalizedText { ["de"] = "Wert" },
                    Editability = FieldEditability.UserEditable
                }
            ]
        };
    }

    private static VariableDefinitions CreateVariableDefinitions(string variableDefinitionsId, string catalogVersion, string variableDefinitionId)
    {
        return new VariableDefinitions
        {
            SchemaVersion = "1",
            CatalogVersion = catalogVersion,
            VariableDefinitionsId = variableDefinitionsId,
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = false,
            Definitions =
            [
                new ReusableVariableDefinition
                {
                    VariableDefinitionId = variableDefinitionId,
                    Name = "value",
                    ValueType = CreateValueType("string")
                }
            ]
        };
    }

    private static JsonElement CreateValueType(string kind)
    {
        using var doc = JsonDocument.Parse($"{{\"kind\":\"{kind}\"}}");
        return doc.RootElement.Clone();
    }

    private static MemoryStream SerializeToStream<T>(T value)
    {
        return new MemoryStream(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value)));
    }
}
