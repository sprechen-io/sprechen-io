using System.Collections.Immutable;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormVoice;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class NameFieldFormTestFixture
{
    internal static FormContract CreateMinimalContract(
        VoiceHintsDefinition? voiceHints = null,
        FormVoiceProfile? formVoiceProfile = null,
        string formDisplayName = "Teil 1",
        PrivacyClass? privacyClass = null,
        SensitiveDataPolicy? sensitiveDataPolicy = null)
    {
        var contract = CreateContract("current", "name", privacyClass, sensitiveDataPolicy);
        contract.DisplayName = new LocalizedText { ["de"] = formDisplayName };
        contract.DefaultLanguage = "de";
        contract.Projections = voiceHints is null && formVoiceProfile is null
            ? null
            : new ContractProjections
            {
                Voice = new VoiceProjection
                {
                    Hints = voiceHints,
                    FormVoiceProfile = formVoiceProfile
                }
            };
        return contract;
    }

    internal static FormContract CreateContract(
        string formId,
        string fieldId,
        PrivacyClass? privacyClass = null,
        SensitiveDataPolicy? sensitiveDataPolicy = null)
    {
        var nameFieldId = FieldId.From(fieldId);

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From(formId),
            SupportedLanguages = ["de"],
            StrictLocalization = true,
            EntryFieldGroupId = FieldGroupId.From("main"),
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("name"),
                    Name = "name",
                    PrivacyClass = privacyClass,
                    SensitiveDataPolicy = sensitiveDataPolicy,
                    ValueType = JsonDocument.Parse("""{"kind":"string"}""").RootElement
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = nameFieldId,
                    VariableId = VariableId.From("name"),
                    Label = new LocalizedText { ["de"] = "Name" },
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members =
                    [
                        new FieldGroupMember { Kind = MemberKinds.Field, FieldId = nameFieldId }
                    ]
                }
            ]
        };
    }

    internal static FormVoiceCommandContext CreateContext(
        FormContract contract,
        VoiceDialogSettings voiceSettings,
        ImmutableArray<(string VariableId, string? SourceFormId)> sharedAdoptions,
        string formDisplayName = "Teil 1",
        bool includeCatalogDescriptions = true,
        string formId = "current")
    {
        var form = new FormDescriptor
        {
            FormId = FormId.From(formId),
            DisplayName = new LocalizedText { ["de"] = formDisplayName },
            Description = includeCatalogDescriptions ? new LocalizedText { ["de"] = formDisplayName } : null,
            LatestContractVersion = "1",
            AvailableContractVersions = ["1"]
        };

        var application = new ApplicationDescriptor
        {
            ApplicationId = "app",
            DisplayName = new LocalizedText { ["de"] = "App" },
            Description = includeCatalogDescriptions ? new LocalizedText { ["de"] = "App" } : null,
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            Forms = [form]
        };

        return new FormVoiceCommandContext(
            SessionIdentity: new FormVoiceCommandSessionIdentity(
                IsoCode: "de",
                ApplicationId: "app",
                FormId: formId,
                WakeWordActivationForms: []),
            Selection: new FormVoiceCommandSelectionContext(
                VoiceSettings: voiceSettings,
                Application: application,
                CompletedFormIds: ImmutableHashSet.Create<string>(StringComparer.OrdinalIgnoreCase),
                Form: form,
                Contract: contract),
            Values: new FormVoiceCommandValueSnapshot(
                ValuesByVariableId: ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
                SharedAdoptions: sharedAdoptions));
    }

    internal static FormFieldSnapshot CreateFieldSnapshot(
        bool codeStyle = false,
        string valueTypeKind = ValueTypeKinds.String,
        bool speakValueInConfirmation = true)
    {
        return new FormFieldSnapshot(
            Identity: new FormFieldIdentitySnapshot(
                FieldId: "name",
                VariableId: "name",
                FieldGroupId: "main"),
            Presentation: new FormFieldPresentationSnapshot(
                FieldGroupTitle: "Main",
                Label: "Name",
                HelpText: null,
                Examples: [],
                Options: []),
            Interaction: new FormFieldInteractionSnapshot(
                CodeStyle: codeStyle,
                InputMode: InputMode.Voice,
                Editability: EditabilityModes.UserEditable,
                ValueTypeKind: valueTypeKind,
                SpeakValueInConfirmation: speakValueInConfirmation));
    }
}
