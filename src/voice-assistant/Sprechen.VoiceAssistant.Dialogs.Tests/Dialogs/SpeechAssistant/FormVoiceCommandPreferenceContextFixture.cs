using System.Collections.Immutable;
using System.Text.Json;
using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandPreferenceContextFixture
{
    internal static FormVoiceCommandGlobalCommandContext CreateLanguage(string? argument)
    {
        var currentForm = CreateMainForm();
        var contract = CreateContract(currentForm.FormId);
        contract.Variables =
        [
            GermanFormTestBuilder.CreateVariable(
                VariableId.From("name"), "name", JsonDocument.Parse("""{"kind":"string"}""").RootElement)
        ];
        contract.Fields =
        [
            new FieldDefinition
            {
                FieldId = FieldId.From("name"),
                VariableId = VariableId.From("name"),
                Label = new LocalizedText { ["de"] = "Name", ["en"] = "Name" },
                Editability = FieldEditability.UserEditable
            }
        ];
        contract.FieldGroups =
        [
            new FieldGroupDefinition
            {
                FieldGroupId = FieldGroupId.From("main"),
                Title = new LocalizedText { ["de"] = "Main", ["en"] = "Main" },
                Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("name") }]
            }
        ];

        var interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: "de",
            new Dictionary<string, string>
            {
                ["name"] = "Max"
            });

        return Create(
            new FormVoiceCommandGlobalCommandRequest(GlobalCommandIds.ChangeLanguage, "de", argument),
            currentForm,
            contract,
            new VoiceDialogSettings(),
            interpreter);
    }

    internal static FormVoiceCommandGlobalCommandContext CreatePoliteness(string? argument, string isoCode = "de")
    {
        var currentForm = CreateMainForm();
        var contract = CreateContract(currentForm.FormId);
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        interpreter
            .Setup(runtime => runtime.GetValuesSnapshotAsync())
            .ReturnsAsync(ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase).Add("name", "Max"));

        return Create(
            new FormVoiceCommandGlobalCommandRequest(GlobalCommandIds.ChangePoliteness, isoCode, argument),
            currentForm,
            contract,
            new VoiceDialogSettings { PolitenessLevel = PolitenessLevel.Formal },
            interpreter.Object);
    }

    private static FormDescriptor CreateMainForm()
        => new()
        {
            FormId = FormId.From("main-form"),
            DisplayName = new LocalizedText { ["de"] = "Hauptformular", ["en"] = "Main form" },
            Description = new LocalizedText { ["de"] = "Hauptformular", ["en"] = "Main form" },
            LatestContractVersion = "1",
            AvailableContractVersions = ["1"]
        };

    private static FormContract CreateContract(FormId formId)
        => new()
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = formId,
            SupportedLanguages = ["de", "en", "fr", "es", "it"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            EntryFieldGroupId = FieldGroupId.From("main")
        };

    private static FormVoiceCommandGlobalCommandContext Create(
        FormVoiceCommandGlobalCommandRequest request,
        FormDescriptor currentForm,
        FormContract contract,
        VoiceDialogSettings voiceSettings,
        IFormDialogRuntime interpreter)
    {
        var application = new ApplicationDescriptor
        {
            ApplicationId = "app",
            DisplayName = new LocalizedText { ["de"] = "App", ["en"] = "App" },
            Description = new LocalizedText { ["de"] = "App", ["en"] = "App" },
            SupportedLanguages = ["de", "en", "fr", "es", "it"],
            DefaultLanguage = "de",
            Forms = [currentForm]
        };

        return new FormVoiceCommandGlobalCommandContext(
            Request: request,
            Selection: new FormVoiceCommandSelectionContext(
                VoiceSettings: voiceSettings,
                Application: application,
                CompletedFormIds: ImmutableHashSet.Create<string>(StringComparer.OrdinalIgnoreCase),
                Form: currentForm,
                Contract: contract),
            Runtime: new FormVoiceCommandGlobalCommandRuntime(
                Interpreter: interpreter,
                Session: new EvaluationSession("session-1", EvaluationChannel.Voice, "app", "app/main-form"),
                StateTracker: new TestFormVoiceCommandDialogStateTracker()));
    }
}
