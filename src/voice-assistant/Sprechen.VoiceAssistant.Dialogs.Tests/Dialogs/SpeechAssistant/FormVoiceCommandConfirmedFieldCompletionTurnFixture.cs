using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandConfirmedFieldCompletionTurnFixture
{
    internal static FormVoiceCommandFieldTurnContext CreateTurnContext(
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
        var contract = new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("current"),
            DisplayName = new LocalizedText { ["de"] = "Teil 1" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            EntryFieldGroupId = FieldGroupId.From("main"),
            Variables = [],
            Fields = [],
            FieldGroups = []
        };

        return NameFieldFormTestFixture.CreateContext(contract, voiceSettings, []);
    }
}
