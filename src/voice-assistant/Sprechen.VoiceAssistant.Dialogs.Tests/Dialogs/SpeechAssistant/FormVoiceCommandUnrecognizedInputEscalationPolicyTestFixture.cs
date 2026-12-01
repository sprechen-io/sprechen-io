using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandUnrecognizedInputEscalationPolicyTestFixture
{
    // Die Farboptionen sind in der Reihenfolge Rot, Grün, Blau angeordnet.
    internal static readonly ImmutableArray<FormChoiceOption> ColorOptions = ImmutableArray.Create(
        new FormChoiceOption("red", "Rot"),
        new FormChoiceOption("green", "Grün"),
        new FormChoiceOption("blue", "Blau"));

    internal static PromptTurn CreatePromptTurn(FormFieldSnapshot field, string isoCode = "de")
        => new(CreateContext(isoCode), field);

    internal static FormFieldSnapshot CreateField(
        string valueTypeKind,
        bool codeStyle = false,
        string fieldId = "field",
        ImmutableArray<FormChoiceOption> options = default,
        bool speakValueInConfirmation = true)
        => new(
            Identity: new FormFieldIdentitySnapshot(FieldId: fieldId, VariableId: fieldId, FieldGroupId: "group"),
            Presentation: new FormFieldPresentationSnapshot(
                FieldGroupTitle: "Group",
                Label: "Feld",
                HelpText: null,
                Examples: [],
                Options: options.IsDefault ? [] : options),
            Interaction: new FormFieldInteractionSnapshot(
                CodeStyle: codeStyle,
                InputMode: InputMode.Voice,
                Editability: EditabilityModes.UserEditable,
                ValueTypeKind: valueTypeKind,
                SpeakValueInConfirmation: speakValueInConfirmation));

    internal static FormVoiceCommandContext CreateContext(string isoCode = "de")
    {
        var form = new FormDescriptor
        {
            FormId = FormId.From("form"),
            DisplayName = new LocalizedText { [isoCode] = "Form" },
            Description = new LocalizedText { [isoCode] = "Form" },
            LatestContractVersion = "1",
            AvailableContractVersions = ["1"]
        };
        var application = new ApplicationDescriptor
        {
            ApplicationId = "app",
            DisplayName = new LocalizedText { [isoCode] = "App" },
            Description = new LocalizedText { [isoCode] = "App" },
            SupportedLanguages = [isoCode],
            DefaultLanguage = isoCode,
            Forms = [form]
        };
        var contract = new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("form"),
            SupportedLanguages = [isoCode],
            EntryFieldGroupId = FieldGroupId.From("group"),
            StrictLocalization = true,
            Variables = [],
            Fields = [],
            FieldGroups = []
        };

        return new FormVoiceCommandContext(
            new FormVoiceCommandSessionIdentity(
                IsoCode: isoCode,
                ApplicationId: "app",
                FormId: "form",
                WakeWordActivationForms: []),
            new FormVoiceCommandSelectionContext(
                new VoiceDialogSettings(),
                application,
                ImmutableHashSet.Create<string>(StringComparer.OrdinalIgnoreCase),
                form,
                contract),
            new FormVoiceCommandValueSnapshot(
                ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
                []));
    }

    internal sealed class PromptTurn(FormVoiceCommandContext context, FormFieldSnapshot field)
    {
        internal FormVoiceCommandContext Context { get; } = context;
        internal FormVoiceCommandUnrecognizedInputEscalationPolicy Policy { get; } = new();

        internal string SelectPrompt(
            string? recognizedTranscript,
            FormRepairReason reason = FormRepairReason.UnparsedUtterance,
            bool offerConstructiveFallback = false,
            bool isPrimaryFieldValueEntry = true)
            => Policy.SelectUnrecognizedInputPrompt(
                Context, field, recognizedTranscript, reason, offerConstructiveFallback,
                isPrimaryFieldValueEntry, isAutoHelpDue: false);
    }
}
