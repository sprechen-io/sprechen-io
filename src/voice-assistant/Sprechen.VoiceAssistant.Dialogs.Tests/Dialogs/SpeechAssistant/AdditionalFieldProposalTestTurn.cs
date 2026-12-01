using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.AdditionalFieldProposalTestContract;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class AdditionalFieldProposalTestTurn
{
    internal static (FormVoiceCommandFieldTurnContext TurnContext, EvaluationSession Session) CreateTurnContext(
        IFormDialogRuntime interpreter,
        FormContract? contract = null,
        string focusedFieldId = "nameField")
    {
        var resolvedContract = contract ?? CreateContract();
        var sessionTelemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var session = new EvaluationSession("additional-field-session", EvaluationChannel.Voice, "app", "app/additionalField");
        var stateTracker = new FormVoiceCommandStateTracker(sessionTelemetry.Object, session);
        var autoHelp = FormVoiceCommandFieldTurnContextTestExtensions.CreateNoRetryAutoHelpTracker(
            stateTracker, interpreter);

        var field = FormVoiceCommandFieldSnapshotTestFixture.CreateEditableField(
            new FormFieldIdentitySnapshot(
                FieldId: focusedFieldId,
                VariableId: focusedFieldId == "noteField" ? "note" : "name",
                FieldGroupId: "main"),
            fieldGroupTitle: "Main",
            label: "Name",
            inputMode: InputMode.Voice,
            valueTypeKind: ValueTypeKinds.String,
            options: []);

        var turnContext = FormVoiceCommandFieldTurnContextTestExtensions.CreateTurnContext(
            CreateContext(resolvedContract),
            interpreter,
            field,
            session,
            stateTracker,
            autoHelp);

        return (turnContext, session);
    }

    private static FormVoiceCommandContext CreateContext(FormContract contract)
    {
        var form = FormVoiceCommandContextFixture.CreateGermanForm("additionalField", "Formular");
        var application = FormVoiceCommandContextFixture.CreateGermanApplication("app", "App", form);

        return FormVoiceCommandContextFixture.CreateEmptyContext(
            new FormVoiceCommandSessionIdentity("de", "app", "additionalField", ["okay", "okay alex"]),
            new VoiceDialogSettings(),
            application,
            form,
            contract);
    }
}
