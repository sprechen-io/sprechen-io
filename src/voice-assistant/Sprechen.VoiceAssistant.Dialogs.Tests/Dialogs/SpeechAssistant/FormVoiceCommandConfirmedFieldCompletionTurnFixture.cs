using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmedFieldCompletionClosingFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandConfirmedFieldCompletionTurnFixture
{
    internal static (
        FormVoiceCommandConfirmedFieldCompletionFlow Flow,
        FormVoiceCommandFieldTurnContext Context,
        FormVoiceCommandStateTracker StateTracker) CreateCompletionTurn(
        Mock<IFormVoiceCommandSpeechService> speech,
        Mock<IEarconPlayer> earcon,
        Mock<IFormDialogRuntime> interpreter,
        FormFieldSnapshot field,
        VoiceDialogSettings? voiceSettings = null,
        FormClosingReviewTurnFlow? closingFlow = null)
    {
        var flow = new FormVoiceCommandConfirmedFieldCompletionFlow(
            speech.Object,
            earcon.Object,
            closingFlow ?? CreateNoopClosingFlow());
        var context = CreateTurnContext(voiceSettings ?? new VoiceDialogSettings(), interpreter.Object, field, out var stateTracker);
        return (flow, context, stateTracker);
    }

    internal static Mock<IFormDialogRuntime> CreateAdvancingInterpreter(FormFieldSnapshot nextField)
    {
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        interpreter.Setup(i => i.TryMoveFocusNextAsync()).ReturnsAsync(true);
        interpreter.Setup(i => i.GetFocusedFieldAsync()).ReturnsAsync(nextField);
        return interpreter;
    }

    internal static Mock<IFormDialogRuntime> CreateLastFieldInterpreter(FormFieldSnapshot field)
    {
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        interpreter.Setup(i => i.TryMoveFocusNextAsync()).ReturnsAsync(false);
        // Der Abschlussdialog benötigt die Kennung des zuletzt bearbeiteten Felds.
        interpreter.Setup(i => i.GetFocusedFieldIdAsync()).ReturnsAsync(field.FieldId);
        interpreter.Setup(i => i.GetFocusedFieldAsync()).ReturnsAsync(field);
        return interpreter;
    }

    private static FormVoiceCommandFieldTurnContext CreateTurnContext(
        VoiceDialogSettings voiceSettings,
        IFormDialogRuntime interpreter,
        FormFieldSnapshot field,
        out FormVoiceCommandStateTracker stateTracker)
    {
        var session = new EvaluationSession("session-completion", EvaluationChannel.Voice, "app", "app/current");
        var context = CreateContext(voiceSettings);
        stateTracker = new FormVoiceCommandStateTracker(Mock.Of<IEvaluationTelemetry>(), session);
        stateTracker.BeginFieldPrompt(field.FieldGroupId);
        stateTracker.BeginListening();
        stateTracker.BeginInterpretation();
        stateTracker.BeginValidation();
        stateTracker.BeginFieldConfirmation();

        var autoHelp = new FormVoiceCommandAutoHelpTracker(
            voiceSettings,
            Mock.Of<IFormVoiceCommandPromptService>(),
            Mock.Of<IFormVoiceCommandDialogStateTracker>(),
            interpreter,
            isoCode: "de");

        return FormVoiceCommandFieldTurnContextTestExtensions.CreateTurnContext(
            context,
            interpreter,
            field,
            session,
            stateTracker,
            autoHelp);
    }

    internal static FormFieldSnapshot CreateFieldSnapshot(string fieldGroupId = "main", string label = "Name")
    {
        var field = CaptureFieldFormFixture.CreateFieldSnapshot("name", label);
        return fieldGroupId == field.FieldGroupId
            ? field
            : field with { Identity = field.Identity with { FieldGroupId = fieldGroupId } };
    }

    private static FormVoiceCommandContext CreateContext(VoiceDialogSettings voiceSettings)
    {
        var contract = GermanMainFormTestContract.Create(
            applicationId: "app",
            formId: FormId.From("current"),
            displayName: new LocalizedText { ["de"] = "Teil 1" },
            defaultLanguage: "de",
            variables: [],
            fields: [],
            fieldGroups: []);

        return NameFieldFormTestFixture.CreateContext(contract, voiceSettings, []);
    }
}
