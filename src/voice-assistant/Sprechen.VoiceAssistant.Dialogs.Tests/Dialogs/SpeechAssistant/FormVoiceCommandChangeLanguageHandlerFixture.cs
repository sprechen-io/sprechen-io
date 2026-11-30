using System.Collections.Immutable;
using System.Text.Json;
using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormVoiceCommandChangeLanguageHandlerFixture
{
    internal FormVoiceCommandChangeLanguageHandlerFixture()
    {
        Handler = new FormVoiceCommandChangeLanguageHandler(
            Telemetry.Object,
            CatalogIntentParserFixtures.LanguageTargets,
            SpeechService.Object);
    }

    internal Mock<IEvaluationTelemetry> Telemetry { get; } = new(MockBehavior.Strict);

    internal Mock<IFormVoiceCommandSpeechService> SpeechService { get; } = new(MockBehavior.Strict);

    internal FormVoiceCommandChangeLanguageHandler Handler { get; }

    internal FormVoiceCommandGlobalCommandContext CreateContext(string? argument)
    {
        var currentForm = new FormDescriptor
        {
            FormId = FormId.From("main-form"),
            DisplayName = new LocalizedText { ["de"] = "Hauptformular", ["en"] = "Main form" },
            Description = new LocalizedText { ["de"] = "Hauptformular", ["en"] = "Main form" },
            LatestContractVersion = "1",
            AvailableContractVersions = ["1"]
        };

        var application = new ApplicationDescriptor
        {
            ApplicationId = "app",
            DisplayName = new LocalizedText { ["de"] = "App", ["en"] = "App" },
            Description = new LocalizedText { ["de"] = "App", ["en"] = "App" },
            SupportedLanguages = ["de", "en", "fr", "es", "it"],
            DefaultLanguage = "de",
            Forms = [currentForm]
        };

        var contract = new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = currentForm.FormId,
            SupportedLanguages = ["de", "en", "fr", "es", "it"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            EntryFieldGroupId = FieldGroupId.From("main"),
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("name"),
                    Name = "name",
                    ValueType = JsonDocument.Parse("""{"kind":"string"}""").RootElement
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("name"),
                    VariableId = VariableId.From("name"),
                    Label = new LocalizedText { ["de"] = "Name", ["en"] = "Name" },
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main", ["en"] = "Main" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("name") }]
                }
            ]
        };

        var interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: "de",
            new Dictionary<string, string>
            {
                ["name"] = "Max"
            });

        return new FormVoiceCommandGlobalCommandContext(
            Request: new FormVoiceCommandGlobalCommandRequest(
                CommandId: GlobalCommandIds.ChangeLanguage,
                IsoCode: "de",
                Argument: argument),
            Selection: new FormVoiceCommandSelectionContext(
                VoiceSettings: new VoiceDialogSettings(),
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
