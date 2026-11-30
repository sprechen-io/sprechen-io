using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FieldErrorHandlingFixture
{
    private const string FieldId = "name";
    private const string FieldLabel = "Name";

    internal FormVoiceCommandFieldErrorHandlingService Service { get; }
    internal EvaluationSession Session { get; }
    internal FormFieldSnapshot Field { get; }
    internal FormVoiceCommandStateTracker StateTracker { get; }
    internal FormVoiceCommandSpokenOutputReplayBuffer ReplayBuffer { get; }

    internal FieldErrorHandlingFixture(
        string sessionId,
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speech)
    {
        ReplayBuffer = new FormVoiceCommandSpokenOutputReplayBuffer();
        Service = new FormVoiceCommandFieldErrorHandlingService(
            telemetry, speech, ReplayBuffer, new CaptureReplayPolicy());
        Session = new EvaluationSession(sessionId, EvaluationChannel.Voice, "app", "app/form");
        Field = CaptureFieldFormFixture.CreateFieldSnapshot(FieldId, FieldLabel);
        StateTracker = new FormVoiceCommandStateTracker(telemetry, Session);
    }

    internal static FormVoiceCommandContext CreateContext()
        => CaptureFieldFormFixture.CreateContext(FieldId, FieldLabel);

    internal void BeginListening()
    {
        StateTracker.BeginFieldPrompt(Field.FieldGroupId);
        StateTracker.BeginListening();
    }

    internal void BeginInterpretation()
    {
        BeginListening();
        StateTracker.BeginInterpretation();
    }

    internal void BeginValidation()
    {
        BeginInterpretation();
        StateTracker.BeginValidation();
    }

    internal Task<FormVoiceCommandFieldHandlingResult> HandleVoiceCaptureFailureAsync(
        string issueCode,
        FormVoiceCommandAutoHelpTracker autoHelp,
        bool autoReplayEligible = true)
        => Service.HandleCaptureFailureAsync(
            CreateTurnContext(CreateCaptureFailureContext(), autoHelp),
            InputModes.Voice,
            issueCode,
            autoReplayEligible,
            CancellationToken.None);

    internal FormVoiceCommandFieldTurnContext CreateTurnContext(
        FormVoiceCommandContext context,
        FormVoiceCommandAutoHelpTracker autoHelp)
        => FormVoiceCommandFieldTurnContextTestExtensions.CreateTurnContext(
            context, Mock.Of<IFormDialogRuntime>(), Field, Session, StateTracker, autoHelp);

    internal FormVoiceCommandFieldTurnContext CreateValidationTurnContext(FormVoiceCommandContext context)
        => FormVoiceCommandFieldTurnContextTestExtensions.CreateTurnContext(
            context,
            Mock.Of<IFormDialogRuntime>(),
            Field,
            Session,
            StateTracker,
            new FormVoiceCommandAutoHelpTracker(
                context.VoiceSettings,
                Mock.Of<IFormVoiceCommandPromptService>(),
                Mock.Of<IFormVoiceCommandDialogStateTracker>(),
                Mock.Of<IFormDialogRuntime>(),
                context.IsoCode));

    internal static FormVoiceCommandAutoHelpTracker CreateAutoHelpTracker()
    {
        var promptService = new Mock<IFormVoiceCommandPromptService>(MockBehavior.Strict);
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);

        return new FormVoiceCommandAutoHelpTracker(
            new VoiceDialogSettings { MaxRetries = 0 },
            promptService.Object,
            new Mock<IFormVoiceCommandDialogStateTracker>().Object,
            interpreter.Object,
            isoCode: "de");
    }

    private static FormVoiceCommandContext CreateCaptureFailureContext()
    {
        var form = new FormDescriptor
        {
            FormId = FormId.From("form"),
            DisplayName = new LocalizedText { ["de"] = "Form" },
            Description = new LocalizedText { ["de"] = "Form" },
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
        var contract = new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("form"),
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables = [],
            Fields = [],
            FieldGroups = []
        };

        return new FormVoiceCommandContext(
            new FormVoiceCommandSessionIdentity(
                IsoCode: "de",
                ApplicationId: "app",
                FormId: "form",
                WakeWordActivationForms: []),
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
