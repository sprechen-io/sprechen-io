using System.Collections.Immutable;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SpellingFormTestContext
{
    public static IFormDialogRuntime CreateInterpreter(FormVoiceCommandContext context)
        => new FormInterpreterRuntimeOwner(
            context.Contract,
            context.IsoCode,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));

    public static FormVoiceCommandStateTracker StartFieldListening(
        IEvaluationTelemetry telemetry,
        EvaluationSession session)
    {
        var tracker = new FormVoiceCommandStateTracker(telemetry, session);
        tracker.BeginFieldPrompt("main");
        tracker.BeginListening();
        return tracker;
    }

    public static FormVoiceCommandContext CreateContext(
        PrivacyClass? privacyClass,
        string isoCode,
        VoiceDialogSettings? voiceSettings = null)
    {
        var form = new FormDescriptor
        {
            FormId = FormId.From("current"),
            DisplayName = new LocalizedText { ["de"] = "Teil 1" },
            Description = new LocalizedText { ["de"] = "Teil 1" },
            LatestContractVersion = "1",
            AvailableContractVersions = ["1"]
        };

        var application = new ApplicationDescriptor
        {
            ApplicationId = "app",
            DisplayName = new LocalizedText { ["de"] = "App" },
            Description = new LocalizedText { ["de"] = "App" },
            SupportedLanguages = ["de", "en", "fr", "es", "it"],
            DefaultLanguage = "de",
            Forms = [form]
        };

        return new FormVoiceCommandContext(
            SessionIdentity: new FormVoiceCommandSessionIdentity(
                IsoCode: isoCode,
                ApplicationId: "app",
                FormId: "current",
                WakeWordActivationForms: ["okay"]),
            Selection: new FormVoiceCommandSelectionContext(
                VoiceSettings: voiceSettings ?? new VoiceDialogSettings(),
                Application: application,
                CompletedFormIds: ImmutableHashSet.Create<string>(StringComparer.OrdinalIgnoreCase),
                Form: form,
                Contract: CreateContract(privacyClass)),
            Values: new FormVoiceCommandValueSnapshot(
                ValuesByVariableId: ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
                SharedAdoptions: []));
    }

    private static FormContract CreateContract(PrivacyClass? privacyClass)
        => new()
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("current"),
            DisplayName = new LocalizedText { ["de"] = "Teil 1", ["en"] = "Part 1", ["fr"] = "Partie 1", ["es"] = "Parte 1", ["it"] = "Parte 1" },
            SupportedLanguages = ["de", "en", "fr", "es", "it"],
            DefaultLanguage = "de",
            StrictLocalization = false,
            EntryFieldGroupId = FieldGroupId.From("main"),
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("name"),
                    Name = "name",
                    ValueType = JsonDocument.Parse("""{"kind":"string"}""").RootElement,
                    PrivacyClass = privacyClass,
                    SensitiveDataPolicy = privacyClass == PrivacyClass.Sensitive
                        ? new SensitiveDataPolicy
                        {
                            ReadbackPolicy = SensitiveDataPolicyDefaults.ReadbackOptInRequired
                        }
                        : null
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("name"),
                    VariableId = VariableId.From("name"),
                    Label = new LocalizedText { ["de"] = "Name", ["en"] = "Name", ["fr"] = "Nom", ["es"] = "Nombre", ["it"] = "Nome" },
                    PreferredInputModes = [InputModes.Spelling],
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main", ["en"] = "Main", ["fr"] = "Main", ["es"] = "Main", ["it"] = "Main" },
                    Members =
                    [
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("name") }
                    ]
                }
            ]
        };
}
