using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class ReadOnlyFieldReadbackTurn
{
    internal static FormVoiceCommandFieldTurnContext CreateTurnContext(bool includeSensitiveField, bool includeValuedField)
    {
        var contract = ReadOnlyFieldReadbackForm.CreateContract(includeSensitiveField, includeValuedField);
        var interpreter = FormReadOnlyFieldNavigationFixture.CreateInterpreter(contract);

        var telemetry = new Mock<IEvaluationTelemetry>();
        var session = new EvaluationSession("readonly-speaker-session", EvaluationChannel.Voice, "app", "app/form");
        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);
        stateTracker.BeginFieldPrompt("main");
        var autoHelp = FormVoiceCommandFieldTurnContextTestExtensions.CreateNoRetryAutoHelpTracker(
            stateTracker, interpreter);

        return FormVoiceCommandFieldTurnContextTestExtensions.CreateTurnContext(
            CreateContext(contract),
            interpreter,
            CreateInputFieldSnapshot(),
            session,
            stateTracker,
            autoHelp,
            () => interpreter);
    }

    private static FormFieldSnapshot CreateInputFieldSnapshot()
        => FormVoiceCommandFieldSnapshotTestFixture.CreateEditableField(
            new FormFieldIdentitySnapshot(
                FieldId: "refField",
                VariableId: "ref",
                FieldGroupId: "main"),
            fieldGroupTitle: "Hauptteil",
            label: "Referenznummer",
            inputMode: InputMode.Voice,
            valueTypeKind: ValueTypeKinds.String,
            options: []);

    private static FormVoiceCommandContext CreateContext(FormContract contract)
    {
        var form = FormVoiceCommandContextFixture.CreateGermanForm("form", "Formular");
        var application = FormVoiceCommandContextFixture.CreateGermanApplication("app", "Anwendung", form);

        return FormVoiceCommandContextFixture.CreateEmptyContext(
            new FormVoiceCommandSessionIdentity("de", "app", "form", []),
            new VoiceDialogSettings { MaxRetries = 0 },
            application,
            form,
            contract);
    }
}
