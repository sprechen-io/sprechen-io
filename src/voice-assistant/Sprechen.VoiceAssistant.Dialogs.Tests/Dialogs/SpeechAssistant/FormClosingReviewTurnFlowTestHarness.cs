using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormClosingReviewTurnFlowTestHarness
{
    private readonly string _isoCode;
    private readonly Mock<IFormDialogRuntime> _interpreter;
    private readonly EvaluationSession _session;
    private readonly FormClosingReviewFixture _review;

    public FormClosingReviewTurnFlowTestHarness(params string?[] transcripts)
        : this("de", new FormClosingReviewFixture(transcripts))
    {
    }

    private FormClosingReviewTurnFlowTestHarness(string isoCode, FormClosingReviewFixture review)
    {
        _isoCode = isoCode;
        _review = review;
        Earcon = new Mock<IEarconPlayer>(MockBehavior.Loose);
        Earcon
            .Setup(e => e.PlayAsync(It.IsAny<EarconId>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        _interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        // Standardmäßig ist beim Abschluss kein Feld ausgewählt. Einzelne Tests simulieren
        // ein weiterhin ausgewähltes letztes Feld oder einen Feldwechsel durch einen Sprung.
        NoFocusedField();
        _session = new EvaluationSession("closing-session", EvaluationChannel.Voice, "app", "app/current");
        StateTracker = new FormVoiceCommandStateTracker(Mock.Of<IEvaluationTelemetry>(), _session);
        StateTracker.BeginFieldPrompt("main");
    }

    public static FormClosingReviewTurnFlowTestHarness ForExplicitSubmit(string isoCode, params string?[] transcripts)
        => new(isoCode, FormClosingReviewFixture.ForExplicitSubmit(transcripts));

    public FormClosingReviewCapture Capture => _review.Capture;

    public FormClosingReviewCommands Commands => _review.Commands;

    public Mock<IEarconPlayer> Earcon { get; }

    public FormVoiceCommandStateTracker StateTracker { get; }

    public Task<FormClosingReviewTurnResult> RunAsync(string? committedValueReadbackPrompt = null)
        => _review.Flow.RunAsync(
            FormClosingReviewFixture.CreateContext(_isoCode, new VoiceDialogSettings()),
            _interpreter.Object,
            _session,
            StateTracker,
            committedValueReadbackPrompt,
            CancellationToken.None);

    public void VerifyCommandRecognized(string commandId, Times times)
        => Commands.VerifyCommandRecognized(_session, commandId, times);

    public void NoFocusedField()
        => _interpreter.Setup(i => i.GetFocusedFieldIdAsync()).ReturnsAsync((string?)null);

    public void FocusedFieldAfterJump()
        => _interpreter
            .SetupSequence(i => i.GetFocusedFieldIdAsync())
            .ReturnsAsync((string?)null)
            .ReturnsAsync("favoriteColor");

    public void FocusedLastFieldThenPrevious()
        => _interpreter
            .SetupSequence(i => i.GetFocusedFieldIdAsync())
            .ReturnsAsync("lastField")
            .ReturnsAsync("previousField");
}
