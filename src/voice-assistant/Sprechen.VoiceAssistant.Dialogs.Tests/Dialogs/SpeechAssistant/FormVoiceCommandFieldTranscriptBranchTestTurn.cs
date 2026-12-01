using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldTranscriptBranchTestTurn
{
    internal static FormVoiceCommandFieldTurnContext CreateAtFieldPrompt(IEvaluationTelemetry telemetry)
        => Create(telemetry, CreateInterpreter(), readyForInterpretation: false);

    internal static FormVoiceCommandFieldTurnContext CreateForInterpretation(
        IEvaluationTelemetry telemetry,
        IFormDialogRuntime? interpreter = null)
        => Create(telemetry, interpreter ?? CreateInterpreter(), readyForInterpretation: true);

    internal static FormVoiceCommandFieldTurnContext CreateForCharacterAccumulation(
        string isoCode,
        Func<Mock<IFormDialogPrivacyReadbackPolicy>>? createPrivacy = null)
        => CreateAccumulationTurn(isoCode, SpellingWorkflowTestFactory.CreateField, createPrivacy);

    internal static FormVoiceCommandFieldTurnContext CreateForDateComponents()
        => CreateAccumulationTurn(
            "de",
            () => DateComponentEntryWorkflowTestFixture.CreateBirthdateField("Geburtsdatum"),
            createPrivacy: null);

    internal static FormVoiceCommandFieldTurnContext CreateAccumulationTurn(
        string isoCode,
        Func<FormFieldSnapshot> createField,
        Func<Mock<IFormDialogPrivacyReadbackPolicy>>? createPrivacy = null)
    {
        var session = AccumulationListeningTurnTestSetup.CreateSession();
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose).Object;
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Loose).Object;
        var privacy = createPrivacy?.Invoke();

        return new FormVoiceCommandFieldTurnContext(
            SpellingWorkflowTestFactory.CreateContext(isoCode),
            interpreter,
            createField(),
            session,
            CreateInterpretingStateTracker(telemetry, session),
            new FormVoiceCommandFieldFeedback(
                new FormVoiceCommandAutoHelpTracker(
                    new VoiceDialogSettings(),
                    new Mock<IFormVoiceCommandPromptService>(MockBehavior.Loose).Object,
                    new Mock<IFormVoiceCommandDialogStateTracker>(MockBehavior.Loose).Object,
                    interpreter,
                    isoCode),
                new FormVoiceCommandUnrecognizedInputEscalationPolicy()),
            (privacy ?? new Mock<IFormDialogPrivacyReadbackPolicy>(MockBehavior.Loose)).Object);
    }

    internal static FormVoiceCommandTranscriptInterpretation CreateUnparsedInterpretation(
        string initialTranscript,
        bool isTextField,
        bool isDigitsMode,
        bool isSpellingMode)
        => new(
            new FormVoiceCommandTranscriptSource(
                TrimmedTranscript: initialTranscript,
                InputTranscript: initialTranscript,
                HasExplicitCommandPrefix: false),
            new FormVoiceCommandParsedCommand(
                HasParsedCommand: false,
                ParsedCommandId: string.Empty,
                ParsedCommandArgument: null,
                CommandSignalClass: string.Empty),
            new FormVoiceCommandInterpretationMode(
                IsTextField: isTextField,
                IsLiteralMode: false,
                IsDigitsMode: isDigitsMode,
                ShouldExecuteParsedCommand: false,
                ShouldExecuteParsedCommandInDigitsMode: false,
                IsSpellingMode: isSpellingMode));

    private static FormVoiceCommandStateTracker CreateInterpretingStateTracker(
        IEvaluationTelemetry telemetry,
        EvaluationSession session)
    {
        var tracker = AccumulationListeningTurnTestSetup.CreateListeningStateTracker(telemetry, session);
        tracker.BeginInterpretation();
        return tracker;
    }

    private static FormVoiceCommandFieldTurnContext Create(
        IEvaluationTelemetry telemetry,
        IFormDialogRuntime interpreter,
        bool readyForInterpretation)
    {
        var contract = NameFieldFormTestFixture.CreateMinimalContract();
        var context = NameFieldFormTestFixture.CreateContext(
            contract, new VoiceDialogSettings { MaxRetries = 0 }, sharedAdoptions: []);
        var field = NameFieldFormTestFixture.CreateFieldSnapshot();
        var session = new EvaluationSession("session-branch-owner", EvaluationChannel.Voice, "app", "app/current");
        var stateTracker = new FormVoiceCommandStateTracker(telemetry, session);
        stateTracker.BeginFieldPrompt(field.FieldGroupId);
        if (readyForInterpretation)
        {
            stateTracker.BeginListening();
            stateTracker.BeginInterpretation();
        }

        var autoHelp = new FormVoiceCommandAutoHelpTracker(
            new VoiceDialogSettings { MaxRetries = 0 },
            Mock.Of<IFormVoiceCommandPromptService>(),
            stateTracker,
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

    internal static IFormDialogRuntime CreateInterpreter()
    {
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        interpreter.As<IFormDialogPrivacyReadbackPolicy>()
            .Setup(i => i.IsVoiceInputAllowedAsync("name"))
            .ReturnsAsync(new VoiceInputAllowedResult(true, SensitiveDataPolicyDefaults.SilentInputFallbackAny));
        return interpreter.Object;
    }
}
