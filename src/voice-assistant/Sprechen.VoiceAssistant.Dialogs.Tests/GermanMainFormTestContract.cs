using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests;

internal static class GermanMainFormTestContract
{
    internal static FormContract Create(
        string applicationId,
        FormId formId,
        List<VariableDefinition> variables,
        List<FieldDefinition> fields,
        List<FieldGroupDefinition> fieldGroups,
        LocalizedText? displayName = null,
        string? defaultLanguage = null)
        => new()
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = applicationId,
            FormId = formId,
            DisplayName = displayName,
            SupportedLanguages = ["de"],
            DefaultLanguage = defaultLanguage,
            StrictLocalization = true,
            EntryFieldGroupId = FieldGroupId.From("main"),
            Variables = variables,
            Fields = fields,
            FieldGroups = fieldGroups
        };

    internal static FormContract CreateSingleField(
        string applicationId,
        FormId formId,
        VariableDefinition variable,
        FieldDefinition field,
        FieldGroupDefinition entryGroup,
        LocalizedText? displayName = null,
        string? defaultLanguage = null)
    {
        var contract = Create(applicationId, formId, [variable], [field], [entryGroup], displayName, defaultLanguage);
        contract.EntryFieldGroupId = entryGroup.FieldGroupId;
        return contract;
    }
}
