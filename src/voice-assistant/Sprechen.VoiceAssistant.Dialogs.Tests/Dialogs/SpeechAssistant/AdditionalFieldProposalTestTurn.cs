using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1;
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
        var autoHelp = new FormVoiceCommandAutoHelpTracker(
            new VoiceDialogSettings { MaxRetries = 0 },
            Mock.Of<IFormVoiceCommandPromptService>(),
            stateTracker,
            interpreter,
            isoCode: "de");

        var field = new FormFieldSnapshot(
            Identity: new FormFieldIdentitySnapshot(
                FieldId: focusedFieldId,
                VariableId: focusedFieldId == "noteField" ? "note" : "name",
                FieldGroupId: "main"),
            Presentation: new FormFieldPresentationSnapshot(
                FieldGroupTitle: "Main",
                Label: "Name",
                HelpText: null,
                Examples: [],
                Options: []),
            Interaction: new FormFieldInteractionSnapshot(
                CodeStyle: false,
                InputMode: InputMode.Voice,
                Editability: EditabilityModes.UserEditable,
                ValueTypeKind: ValueTypeKinds.String,
                SpeakValueInConfirmation: true));

        var turnContext = new FormVoiceCommandFieldTurnContext(
            CreateContext(resolvedContract),
            interpreter,
            field,
            session,
            stateTracker,
            new FormVoiceCommandFieldFeedback(autoHelp, new FormVoiceCommandUnrecognizedInputEscalationPolicy()),
            interpreter as IFormDialogPrivacyReadbackPolicy ?? Mock.Of<IFormDialogPrivacyReadbackPolicy>());

        return (turnContext, session);
    }

    private static FormVoiceCommandContext CreateContext(FormContract contract)
    {
        var form = new FormDescriptor
        {
            FormId = FormId.From("additionalField"),
            DisplayName = new LocalizedText { ["de"] = "Formular" },
            Description = new LocalizedText { ["de"] = "Formular" },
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
            new FormVoiceCommandSessionIdentity(
                IsoCode: "de",
                ApplicationId: "app",
                FormId: "additionalField",
                WakeWordActivationForms: ["okay", "okay alex"]),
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
}
