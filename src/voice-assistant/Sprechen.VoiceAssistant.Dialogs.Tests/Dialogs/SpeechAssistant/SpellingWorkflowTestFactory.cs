using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Erzeugt gemeinsame Testkontexte und ein Textfeld im Buchstabiermodus
/// mit der Variablen name.
/// </summary>
internal static class SpellingWorkflowTestFactory
{
    public static FormFieldSnapshot CreateField()
        => new(
            Identity: new FormFieldIdentitySnapshot(FieldId: "name", VariableId: "name", FieldGroupId: "main"),
            Presentation: new FormFieldPresentationSnapshot(
                FieldGroupTitle: "Main",
                Label: "Name",
                HelpText: null,
                Examples: [],
                Options: []),
            Interaction: new FormFieldInteractionSnapshot(
                CodeStyle: false,
                InputMode: InputMode.Spelling,
                Editability: EditabilityModes.UserEditable,
                ValueTypeKind: ValueTypeKinds.String,
                SpeakValueInConfirmation: true));

    public static FormVoiceCommandContext CreateContext(string isoCode)
        => CreateContext(isoCode, wakeWordActivationForms: []);

    /// <summary>
    /// Erzeugt einen Kontext mit Aktivierungsformen für die Erkennung ausdrücklich aktivierter Befehle.
    /// </summary>
    public static FormVoiceCommandContext CreateContext(string isoCode, ImmutableArray<string> wakeWordActivationForms)
        => CharacterWorkflowTestContext.Create(isoCode, wakeWordActivationForms);
}
