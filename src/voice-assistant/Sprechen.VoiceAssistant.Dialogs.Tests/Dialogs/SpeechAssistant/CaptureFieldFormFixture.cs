using System.Collections.Immutable;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class CaptureFieldFormFixture
{
    internal static FormFieldSnapshot CreateFieldSnapshot(
        string fieldId,
        string fieldLabel,
        string valueTypeKind = ValueTypeKinds.String,
        ImmutableArray<FormChoiceOption> options = default)
        => new(
            Identity: new FormFieldIdentitySnapshot(
                FieldId: fieldId,
                VariableId: fieldId,
                FieldGroupId: "main"),
            Presentation: new FormFieldPresentationSnapshot(
                FieldGroupTitle: "Main",
                Label: fieldLabel,
                HelpText: null,
                Examples: [],
                Options: options.IsDefault ? [] : options),
            Interaction: new FormFieldInteractionSnapshot(
                CodeStyle: false,
                InputMode: InputMode.Voice,
                Editability: EditabilityModes.UserEditable,
                ValueTypeKind: valueTypeKind,
                SpeakValueInConfirmation: true));

    internal static FormVoiceCommandContext CreateContext(
        string fieldId,
        string fieldLabel,
        VoiceDialogSettings? voiceSettings = null)
        => NameFieldFormTestFixture.CreateContext(
            CreateContract(fieldId, fieldLabel),
            voiceSettings ?? new VoiceDialogSettings { MaxRetries = 0 },
            []);

    private static FormContract CreateContract(string fieldId, string fieldLabel)
    {
        var variableId = VariableId.From(fieldId);
        var contractFieldId = FieldId.From(fieldId);
        var groupId = FieldGroupId.From("main");
        var variable = new VariableDefinition
        {
            VariableId = variableId,
            Name = fieldId,
            ValueType = JsonDocument.Parse("""{"kind":"string"}""").RootElement
        };
        var field = new FieldDefinition
        {
            FieldId = contractFieldId,
            VariableId = variableId,
            Label = new LocalizedText { ["de"] = fieldLabel },
            Editability = FieldEditability.UserEditable
        };
        var group = new FieldGroupDefinition
        {
            FieldGroupId = groupId,
            Title = new LocalizedText { ["de"] = "Main" },
            Members = [new FieldGroupMember { Kind = MemberKinds.Field, FieldId = contractFieldId }]
        };

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("current"),
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            EntryFieldGroupId = groupId,
            Variables = [variable],
            Fields = [field],
            FieldGroups = [group]
        };
    }
}
