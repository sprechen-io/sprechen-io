using System.Collections.Immutable;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormVoice;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Speech.TestDoubles;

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
            Fields = [GermanFormTestBuilder.CreateField(fieldId, "name", "Name", FieldEditability.UserEditable)],
            FieldGroups = [GermanFormTestBuilder.CreateGroup("main", "Main", fieldId)]
        };
    }

    internal static FormVoiceCommandContext CreateContext(
        FormContract contract,
        VoiceDialogSettings voiceSettings,
        ImmutableArray<(string VariableId, string? SourceFormId)> sharedAdoptions,
        string formDisplayName = "Teil 1",
        bool includeCatalogDescriptions = true,
        string formId = "current",
        string isoCode = "de")
    {
        var form = new FormDescriptor
        {
            FormId = FormId.From(formId),
            DisplayName = new LocalizedText { [isoCode] = formDisplayName },
            Description = includeCatalogDescriptions ? new LocalizedText { [isoCode] = formDisplayName } : null,
            LatestContractVersion = "1",
            AvailableContractVersions = ["1"]
        };

        var application = new ApplicationDescriptor
        {
            ApplicationId = "app",
            DisplayName = new LocalizedText { [isoCode] = "App" },
            Description = includeCatalogDescriptions ? new LocalizedText { [isoCode] = "App" } : null,
            SupportedLanguages = [isoCode],
            DefaultLanguage = isoCode,
            Forms = [form]
        };

        return new FormVoiceCommandContext(
            SessionIdentity: new FormVoiceCommandSessionIdentity(
                IsoCode: isoCode,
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
