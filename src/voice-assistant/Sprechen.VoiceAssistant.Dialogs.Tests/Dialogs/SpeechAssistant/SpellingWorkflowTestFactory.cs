using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Erzeugt gemeinsame Testkontexte und ein Textfeld im Buchstabiermodus
/// mit der Variablen name.
/// </summary>
internal static class SpellingWorkflowTestFactory
{
    public static FormFieldSnapshot CreateField() => CreateField(InputMode.Spelling);

    internal static FormFieldSnapshot CreateField(InputMode inputMode)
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
                InputMode: inputMode,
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

    public static SpellingBlockReadback CreateBlockReadback(
        Mock<IFormVoiceCommandSpeechService> speech,
        bool spellOutAllowed,
        Func<string, string, string> render)
    {
        var privacy = CreateSpellOutPrivacy(spellOutAllowed);
        var renderer = CreateRenderer(render);
        return new SpellingBlockReadback(speech.Object, privacy.Object, renderer.Object);
    }

    public static Mock<IFormDialogPrivacyReadbackPolicy> CreateSpellOutPrivacy(bool spellOutAllowed)
    {
        var privacy = new Mock<IFormDialogPrivacyReadbackPolicy>(MockBehavior.Loose);
        privacy
            .Setup(p => p.IsSpellOutAllowedInConfirmationAsync(It.IsAny<string>()))
            .ReturnsAsync(spellOutAllowed);
        return privacy;
    }

    public static Mock<IPhoneticSpellOutRenderer> CreateValueRenderer()
        => CreateRenderer((value, _) => $"PHON[{value}]");

    private static Mock<IPhoneticSpellOutRenderer> CreateRenderer(Func<string, string, string> render)
    {
        var renderer = new Mock<IPhoneticSpellOutRenderer>(MockBehavior.Loose);
        renderer
            .Setup(r => r.Render(It.IsAny<string>(), It.IsAny<string>()))
            .Returns(render);
        return renderer;
    }
}
