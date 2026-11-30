using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldApplyFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.NameFieldFormTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class RejectedSpellingCaptureFixture
{
    private readonly Mock<IFormVoiceCommandSpeechService> _speechService = new(MockBehavior.Loose);
    private readonly Mock<IFormVoiceCommandSubmissionService> _submissionService = new(MockBehavior.Strict);
    private readonly EvaluationSession _session;
    private readonly FormVoiceCommandContext _context;

    internal Mock<IEvaluationTelemetry> Telemetry { get; } = new(MockBehavior.Loose);
    internal Mock<IEarconPlayer> EarconPlayer { get; } = new(MockBehavior.Loose);
    internal Mock<IFormVoiceCommandGlobalCommandRouter> Router { get; } = new(MockBehavior.Strict);
    internal Mock<IFormDialogRuntime> Interpreter { get; } = new(MockBehavior.Loose);
    internal List<string> SpokenPrompts { get; } = [];
    internal List<string> CapturePrompts { get; } = [];
    internal FormFieldSnapshot Field { get; } = CreateFieldSnapshot();
    internal FormVoiceCommandStateTracker StateTracker { get; }

    internal RejectedSpellingCaptureFixture(string sessionId, SpeechCaptureResult answer)
    {
        _speechService.ForwardConfirmationCaptureToValueCapture();
        _speechService
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, VoiceDialogSettings, CancellationToken>((text, _, _, _) => SpokenPrompts.Add(text))
            .Returns(Task.CompletedTask);
        _speechService
            .Setup(s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, RecognitionProfile, SpeechKeyterms?, CancellationToken>(
                (prompt, _, _, _, _, _, _, _) => CapturePrompts.Add(prompt))
            .ReturnsAsync(answer);

        Interpreter
            .Setup(i => i.GetValuesSnapshotAsync())
            .ReturnsAsync(ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));
        Interpreter.As<IFormDialogPrivacyReadbackPolicy>()
            .Setup(i => i.IsSpellOutAllowedInConfirmationAsync("name"))
            .ReturnsAsync(false);

        _context = CreateContext(CreateMinimalContract(), new VoiceDialogSettings { MaxRetries = 0 }, []);
        _session = new EvaluationSession(sessionId, EvaluationChannel.Voice, "app", "app/current");
        StateTracker = new FormVoiceCommandStateTracker(Telemetry.Object, _session);
    }

    internal Task<FormVoiceCommandFieldHandlingResult> ApplyAsync(
        string transcript,
        int confidence,
        FormVoiceCommandAutoHelpTracker? autoHelp = null)
    {
        var service = CreateService(Telemetry.Object, _speechService.Object, Router.Object, _submissionService.Object, EarconPlayer.Object);
        PrepareTrackerForApply(StateTracker, Field.FieldGroupId);
        var turnContext = new FormVoiceCommandFieldTurnContext(
            _context,
            Interpreter.Object,
            Field,
            _session,
            StateTracker,
            new FormVoiceCommandFieldFeedback(
                autoHelp ?? CreateAutoHelpTracker(Interpreter.Object),
                new FormVoiceCommandUnrecognizedInputEscalationPolicy()),
            Interpreter.As<IFormDialogPrivacyReadbackPolicy>().Object);

        return service.ApplyAsync(
            turnContext,
            new FormVoiceCommandFieldApplyRequest(InputMode.Spelling, transcript, ambiguityTelemetry: null, sttConfidencePercent: confidence),
            CancellationToken.None);
    }
}
