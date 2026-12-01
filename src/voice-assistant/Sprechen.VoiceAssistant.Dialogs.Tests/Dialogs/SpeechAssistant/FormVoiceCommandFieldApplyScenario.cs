using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldApplyFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormVoiceCommandFieldApplyScenario
{
    private readonly IEvaluationTelemetry _telemetry;
    private readonly FormVoiceCommandFieldApplyService _service;

    internal EvaluationSession Session { get; }
    internal Mock<IFormVoiceCommandGlobalCommandRouter> Router { get; } = new(MockBehavior.Strict);
    internal Mock<IFormVoiceCommandSubmissionService> SubmissionService { get; } = new(MockBehavior.Strict);

    internal FormVoiceCommandFieldApplyScenario(
        string sessionId,
        IEvaluationTelemetry telemetry,
        IFormVoiceCommandSpeechService speechService,
        IEarconPlayer? earconPlayer = null,
        IEarconPlayer? spellingEarconPlayer = null)
    {
        Session = new EvaluationSession(sessionId, EvaluationChannel.Voice, "app", "app/current");
        _telemetry = telemetry;
        _service = CreateService(telemetry, speechService, Router.Object, SubmissionService.Object,
            earconPlayer, spellingEarconPlayer);
    }

    internal static Mock<IFormVoiceCommandSpeechService> CreateSpeechWithGermanPromptPlayback(
        Action<string>? recordPrompt = null)
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var playback = speechService.Setup(s => s.SpeakSafeAsync(
            It.IsAny<string>(), "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()));
        if (recordPrompt is not null)
        {
            playback.Callback<string, string, VoiceDialogSettings, CancellationToken>(
                (prompt, _, _, _) => recordPrompt(prompt));
        }

        playback.Returns(Task.CompletedTask);
        return speechService;
    }

    internal FormVoiceCommandFieldTurnContext PrepareTurn(
        FormVoiceCommandContext context,
        IFormDialogRuntime interpreter,
        FormFieldSnapshot field)
    {
        var stateTracker = new FormVoiceCommandStateTracker(_telemetry, Session);
        PrepareTrackerForApply(stateTracker, field.FieldGroupId);
        return FormVoiceCommandFieldTurnContextTestExtensions.CreateApplyTurnContext(
            context, interpreter, field, Session, stateTracker);
    }

    internal Task<FormVoiceCommandFieldHandlingResult> ApplyAsync(
        FormVoiceCommandFieldTurnContext turn,
        string transcriptForApply,
        int? sttConfidencePercent,
        InputMode expectedInputMode = InputMode.Voice)
        => _service.ApplyCapturedTranscriptAsync(
            turn, expectedInputMode, transcriptForApply, sttConfidencePercent, CancellationToken.None);
}
