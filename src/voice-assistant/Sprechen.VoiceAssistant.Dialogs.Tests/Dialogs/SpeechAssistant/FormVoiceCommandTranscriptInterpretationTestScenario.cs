using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandTranscriptInterpretationTestScenario
{
    internal static FormVoiceCommandTranscriptInterpretation InterpretTextField(
        string transcript,
        InputMode inputMode = InputMode.Voice,
        ImmutableArray<string> wakeWordSuffixes = default)
        => Interpret(transcript, CreateTextFieldSnapshot(inputMode), inputMode, wakeWordSuffixes);

    internal static FormVoiceCommandTranscriptInterpretation InterpretChoiceField(
        string transcript,
        FormFieldSnapshot field)
        => Interpret(transcript, field, InputMode.Voice, wakeWordSuffixes: default);

    private static FormVoiceCommandTranscriptInterpretation Interpret(
        string transcript,
        FormFieldSnapshot field,
        InputMode expectedInputMode,
        ImmutableArray<string> wakeWordSuffixes)
    {
        var service = new FormVoiceCommandTranscriptInterpretationService();
        var contract = NameFieldFormTestFixture.CreateMinimalContract();
        var context = CreateContext(contract, wakeWordSuffixes);
        return service.Interpret(context, field, expectedInputMode, transcript);
    }

    internal static FormFieldSnapshot CreateCareChoiceFieldSnapshot()
    {
        return CreateSingleSelectFieldSnapshot(
        [
            new FormChoiceOption("pflege", "Hilfe zur Pflege"),
            new FormChoiceOption("haushalt", "Hilfe im Haushalt")
        ]);
    }

    internal static FormFieldSnapshot CreateSingleSelectFieldSnapshot(ImmutableArray<FormChoiceOption> options)
    {
        return new FormFieldSnapshot(
            Identity: new FormFieldIdentitySnapshot(
                FieldId: "choice",
                VariableId: "choice",
                FieldGroupId: "main"),
            Presentation: new FormFieldPresentationSnapshot(
                FieldGroupTitle: "Main",
                Label: "Auswahl",
                HelpText: null,
                Examples: [],
                Options: options),
            Interaction: new FormFieldInteractionSnapshot(
                CodeStyle: false,
                InputMode: InputMode.Voice,
                Editability: EditabilityModes.UserEditable,
                ValueTypeKind: ValueTypeKinds.Enum,
                SpeakValueInConfirmation: true));
    }

    private static FormFieldSnapshot CreateTextFieldSnapshot(InputMode inputMode)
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
                CodeStyle: false,
                InputMode: inputMode,
                Editability: EditabilityModes.UserEditable,
                ValueTypeKind: ValueTypeKinds.String,
                SpeakValueInConfirmation: true));
    }

    private static FormVoiceCommandContext CreateContext(FormContract contract, ImmutableArray<string> wakeWordSuffixes)
    {
        // Diese Tests verwenden standardmäßig „okay“ als akzeptierte Aktivierungsform im Sitzungskontext.
        if (wakeWordSuffixes.IsDefaultOrEmpty)
        {
            wakeWordSuffixes = ["okay"];
        }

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
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            Forms = [form]
        };

        return new FormVoiceCommandContext(
            SessionIdentity: new FormVoiceCommandSessionIdentity(
                IsoCode: "de",
                ApplicationId: "app",
                FormId: "current",
                WakeWordActivationForms: wakeWordSuffixes),
            Selection: new FormVoiceCommandSelectionContext(
                VoiceSettings: new VoiceDialogSettings(),
                Application: application,
                CompletedFormIds: ImmutableHashSet.Create<string>(StringComparer.OrdinalIgnoreCase),
                Form: form,
                Contract: contract),
            Values: new FormVoiceCommandValueSnapshot(
                ValuesByVariableId: ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
                SharedAdoptions: []));
    }
}
