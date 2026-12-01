using System.Collections.Immutable;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldSnapshotTestFixture
{
    internal static FormFieldSnapshot CreateEditableField(
        FormFieldIdentitySnapshot identity,
        string fieldGroupTitle,
        string label,
        InputMode inputMode,
        string valueTypeKind,
        ImmutableArray<FormChoiceOption> options)
        => new(
            Identity: identity,
            Presentation: new FormFieldPresentationSnapshot(
                FieldGroupTitle: fieldGroupTitle,
                Label: label,
                HelpText: null,
                Examples: [],
                Options: options),
            Interaction: new FormFieldInteractionSnapshot(
                CodeStyle: false,
                InputMode: inputMode,
                Editability: EditabilityModes.UserEditable,
                ValueTypeKind: valueTypeKind,
                SpeakValueInConfirmation: true));
}
