using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandConfirmationReaskTurn
{
    internal static FormVoiceCommandFieldTurnContext Create(
        IFormDialogRuntime interpreter,
        IEvaluationTelemetry telemetry,
        EvaluationSession session,
        bool autoAdvanceAfterCommit)
    {
        var privacy = new Mock<IFormDialogPrivacyReadbackPolicy>(MockBehavior.Loose);
        privacy.Setup(p => p.IsSpellOutAllowedInConfirmationAsync(It.IsAny<string>())).ReturnsAsync(true);
        privacy.Setup(p => p.RequiresReadbackOptInAsync(It.IsAny<string>())).ReturnsAsync(false);
        var context = SpellingWorkflowTestFactory.CreateContext("de", ["okay alex"]);
        // Ohne automatisches Weiterrücken genügt die Fortsetzungsansage.
        // Tests des Fokuswechsels schalten das Vorrücken ausdrücklich ein.
        context = context with
        {
            Selection = context.Selection with { VoiceSettings = new VoiceDialogSettings { AutoAdvanceAfterCommit = autoAdvanceAfterCommit } }
        };
        var stateTracker = new FormVoiceCommandStateTracker(telemetry, session);
        // Vor der Bestätigung dieselben Phasen wie im Anwendungsablauf durchlaufen:
        // Aufforderung, Zuhören, Interpretation und Validierung.
        stateTracker.BeginFieldPrompt("main");
        stateTracker.BeginListening();
        stateTracker.BeginInterpretation();
        stateTracker.BeginValidation();
        return FormVoiceCommandFieldTurnContextTestExtensions.CreateTurnContext(
            context,
            interpreter,
            Field("name", "main"),
            session,
            stateTracker,
            new FormVoiceCommandAutoHelpTracker(
                context.VoiceSettings,
                new Mock<IFormVoiceCommandPromptService>(MockBehavior.Loose).Object,
                new Mock<IFormVoiceCommandDialogStateTracker>(MockBehavior.Loose).Object,
                interpreter,
                "de"),
            () => privacy.Object);
    }

    internal static FormFieldSnapshot Field(string fieldId, string fieldGroupId)
        => new(
            Identity: new FormFieldIdentitySnapshot(FieldId: fieldId, VariableId: fieldId, FieldGroupId: fieldGroupId),
            Presentation: new FormFieldPresentationSnapshot(
                FieldGroupTitle: fieldGroupId,
                Label: fieldId,
                HelpText: null,
                Examples: [],
                Options: []),
            Interaction: new FormFieldInteractionSnapshot(
                CodeStyle: false,
                InputMode: InputMode.Voice,
                Editability: EditabilityModes.UserEditable,
                ValueTypeKind: ValueTypeKinds.String,
                SpeakValueInConfirmation: true));
}
