using System.Collections.Immutable;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandAllowBargeInTestContext
{
    internal static FormVoiceCommandGlobalCommandContext CreateContext(
        string commandId,
        string isoCode,
        VoiceDialogSettings voiceSettings)
    {
        var contract = CreateContract(isoCode);
        var interpreter = new FormInterpreterRuntimeOwner(contract, requestedIsoCode: isoCode, ImmutableDictionary<string, string>.Empty);

        var form = new FormDescriptor
        {
            FormId = FormId.From("form"),
            DisplayName = new LocalizedText { [isoCode] = "Formular" },
            Description = new LocalizedText { [isoCode] = "Formular" },
            LatestContractVersion = "1",
            AvailableContractVersions = ["1"]
        };

        var application = new ApplicationDescriptor
        {
            ApplicationId = "app",
            DisplayName = new LocalizedText { [isoCode] = "Anwendung" },
            Description = new LocalizedText { [isoCode] = "Anwendung" },
            SupportedLanguages = [isoCode],
            DefaultLanguage = isoCode,
            Forms = [form]
        };

        return new FormVoiceCommandGlobalCommandContext(
            Request: new FormVoiceCommandGlobalCommandRequest(
                CommandId: commandId,
                IsoCode: isoCode,
                Argument: null),
            Selection: new FormVoiceCommandSelectionContext(
                VoiceSettings: voiceSettings,
                Application: application,
                CompletedFormIds: ImmutableHashSet<string>.Empty.WithComparer(StringComparer.OrdinalIgnoreCase),
                Form: form,
                Contract: contract),
            Runtime: new FormVoiceCommandGlobalCommandRuntime(
                Interpreter: interpreter,
                Session: new EvaluationSession("session", EvaluationChannel.Voice, "test-app", "form-1"),
                StateTracker: new TestFormVoiceCommandDialogStateTracker()));
    }

    private static FormContract CreateContract(string isoCode)
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("form"),
            DisplayName = new LocalizedText { [isoCode] = "Formular" },
            SupportedLanguages = [isoCode],
            DefaultLanguage = isoCode,
            StrictLocalization = true,
            EntryFieldGroupId = FieldGroupId.From("main"),
            Variables =
            [
                GermanFormTestBuilder.CreateVariable(
                    VariableId.From("name"), "name", JsonDocument.Parse("""{"kind":"string"}""").RootElement)
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("name"),
                    VariableId = VariableId.From("name"),
                    Label = new LocalizedText { [isoCode] = "Name" },
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { [isoCode] = "Hauptteil" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("name") }]
                }
            ]
        };
    }
}
