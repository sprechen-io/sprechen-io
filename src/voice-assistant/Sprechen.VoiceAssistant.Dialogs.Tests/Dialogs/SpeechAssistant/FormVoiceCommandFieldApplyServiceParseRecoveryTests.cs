using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldApplyFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.NameFieldFormTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldApplyServiceTests))]
public sealed class FormVoiceCommandFieldApplyServiceParseRecoveryTests
{
    [Fact]
    public async Task ApplyAsync_DateParseFailure_DoesNotAppendConstructiveFallbackOffer()
    {
        var recovery = new FormVoiceCommandFieldParseRecoveryFixture(
            "session-date-parse-failure", ValueTypeKinds.Date, "achter Januar");

        await recovery.ApplyRejectedTranscriptAsync();
        await recovery.ApplyRejectedTranscriptAsync();

        var expectedOffer = FormDateComponentPromptBuilder.GetDateComponentEntryAvailablePrompt(
            recovery.Contract,
            recovery.Context.IsoCode,
            recovery.Context.VoiceSettings.GetPolitenessLevel());
        Assert.Equal(2, recovery.SpokenPrompts.Count);
        Assert.DoesNotContain(expectedOffer, recovery.SpokenPrompts[^1], StringComparison.Ordinal);
        recovery.Interpreter.Verify(i => i.TryApplyTranscriptAsync("achter Januar"), Times.Exactly(2));
        recovery.Router.VerifyNoOtherCalls();
        recovery.SubmissionService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ApplyAsync_FreeTextParseFailure_KeepsConstructiveFallbackOffer()
    {
        var recovery = new FormVoiceCommandFieldParseRecoveryFixture(
            "session-free-text-parse-failure", ValueTypeKinds.String, "unverstaendlich");

        await recovery.ApplyRejectedTranscriptAsync();
        await recovery.ApplyRejectedTranscriptAsync();

        var expectedOffer = FormSpellingOverrideDiscoveryPromptBuilder.GetSpellingOverrideAvailablePrompt(
            recovery.Contract,
            recovery.Context.IsoCode,
            recovery.Context.VoiceSettings.GetPolitenessLevel());
        Assert.Equal(2, recovery.SpokenPrompts.Count);
        Assert.Contains(expectedOffer, recovery.SpokenPrompts[^1], StringComparison.Ordinal);
        recovery.Interpreter.Verify(i => i.TryApplyTranscriptAsync("unverstaendlich"), Times.Exactly(2));
        recovery.Router.VerifyNoOtherCalls();
        recovery.SubmissionService.VerifyNoOtherCalls();
    }
}

internal sealed class FormVoiceCommandFieldParseRecoveryFixture
{
    private readonly string _transcript;
    private readonly FormVoiceCommandFieldApplyService _service;
    private readonly FormFieldSnapshot _field;
    private readonly EvaluationSession _session;
    private readonly FormVoiceCommandStateTracker _stateTracker;
    private readonly FormVoiceCommandAutoHelpTracker _autoHelp;
    private readonly FormVoiceCommandUnrecognizedInputEscalationPolicy _escalation = new();

    internal FormContract Contract { get; } = CreateMinimalContract();
    internal FormVoiceCommandContext Context { get; }
    internal List<string> SpokenPrompts { get; } = [];
    internal Mock<IFormDialogRuntime> Interpreter { get; } = new(MockBehavior.Strict);
    internal Mock<IFormVoiceCommandGlobalCommandRouter> Router { get; } = new(MockBehavior.Strict);
    internal Mock<IFormVoiceCommandSubmissionService> SubmissionService { get; } = new(MockBehavior.Strict);

    internal FormVoiceCommandFieldParseRecoveryFixture(string sessionId, string valueTypeKind, string transcript)
    {
        _transcript = transcript;
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, VoiceDialogSettings, CancellationToken>((prompt, _, _, _) => SpokenPrompts.Add(prompt))
            .Returns(Task.CompletedTask);

        _service = CreateService(telemetry.Object, speechService.Object, Router.Object, SubmissionService.Object);
        Context = CreateContext(Contract, new VoiceDialogSettings { MaxRetries = 0 }, []);
        _field = CreateFieldSnapshot(valueTypeKind: valueTypeKind);
        _session = new EvaluationSession(sessionId, EvaluationChannel.Voice, "app", "app/current");
        Interpreter
            .Setup(i => i.TryApplyTranscriptAsync(transcript))
            .ReturnsAsync(new FormInputResult(ValueCaptured: false, Violations: []));

        _stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, _session);
        _autoHelp = CreateAutoHelpTracker(Interpreter.Object);
    }

    internal async Task ApplyRejectedTranscriptAsync()
    {
        PrepareTrackerForApply(_stateTracker, _field.FieldGroupId);
        var interpreter = Interpreter.Object;
        var turnContext = new FormVoiceCommandFieldTurnContext(
            Context,
            interpreter,
            _field,
            _session,
            _stateTracker,
            new FormVoiceCommandFieldFeedback(_autoHelp, _escalation),
            interpreter as IFormDialogPrivacyReadbackPolicy ?? Mock.Of<IFormDialogPrivacyReadbackPolicy>());

        await _service.ApplyAsync(
                turnContext,
                new FormVoiceCommandFieldApplyRequest(
                    InputMode.Voice,
                    _transcript,
                    ambiguityTelemetry: null,
                    sttConfidencePercent: null),
                CancellationToken.None)
            .ConfigureAwait(false);
    }
}
