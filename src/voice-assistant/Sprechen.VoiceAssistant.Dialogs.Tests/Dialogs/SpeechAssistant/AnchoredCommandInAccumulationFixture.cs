using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Testaufbau für Befehle während einer zusammengesetzten Eingabe. Produktive Ablaufdienste
/// arbeiten mit einem Parser-Mock, der festgelegte Wörter in Buchstaben oder Ziffern übersetzt.
/// Ein weiterer Mock prüft die erwarteten Aufrufe der Befehlsweiterleitung und kann bei einem Sprung das aktuelle Feld wechseln.
/// </summary>
internal sealed class AnchoredCommandInAccumulationFixture
{
    private static readonly ImmutableArray<string> WakeWords = ["okay alex"];

    private readonly AnchoredAccumulationSpeech _speech = new();
    private readonly Mock<IFormDialogRuntime> _interpreter = new(MockBehavior.Loose);
    private FormFieldSnapshot _focusedField;

    public AnchoredCommandInAccumulationFixture()
    {
        Parser = AnchoredAccumulationParser.Create();
        _speech.Setup();

        Router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        _focusedField = CreateField(InputMode.Spelling);
        _interpreter.Setup(i => i.GetFocusedFieldAsync()).ReturnsAsync(() => _focusedField);
    }

    public Mock<IFormTranscriptParser> Parser { get; }

    public Mock<IFormVoiceCommandGlobalCommandRouter> Router { get; }

    public List<string> Spoken => _speech.Spoken;

    public int RemainingCaptures => _speech.RemainingCaptures;

    public void RouterReturnsNull(string commandId)
        => Router
            .Setup(r => r.TryHandleAsync(It.Is<CommandId>(c => c.Value == commandId), It.IsAny<FormVoiceCommandGlobalCommandContext>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((VoiceCommandDialogResult?)null);

    // Der Handler wechselt den Fokus und liefert danach null, wie der echte Sprung-Handler.
    public void RouterMovesFocusTo(string commandId, string expectedArgument, FormFieldSnapshot target)
        => Router
            .Setup(r => r.TryHandleAsync(
                It.Is<CommandId>(c => c.Value == commandId),
                It.Is<FormVoiceCommandGlobalCommandContext>(c => string.Equals(c.Request.Argument, expectedArgument, StringComparison.OrdinalIgnoreCase)),
                It.IsAny<CancellationToken>()))
            .Returns<CommandId, FormVoiceCommandGlobalCommandContext, CancellationToken>((_, _, _) =>
            {
                _focusedField = target;
                return Task.FromResult<VoiceCommandDialogResult?>(null);
            });

    public FormFieldSnapshot CreateField(InputMode inputMode, string fieldId = "name")
        => AnchoredAccumulationFields.Create(inputMode, fieldId);

    public async Task<CharacterAccumulationResult> RunSpellingAsync(string initialTranscript, params (string? Transcript, int? Confidence)[] captures)
    {
        _speech.Enqueue(captures);
        var evaluationTelemetry = new Mock<IEvaluationFormTelemetry>(MockBehavior.Loose).Object;
        var renderer = new Mock<IPhoneticSpellOutRenderer>(MockBehavior.Loose);
        renderer.Setup(r => r.Render(It.IsAny<string>(), It.IsAny<string>())).Returns<string, string>((value, _) => $"PHON[{value}]");
        var privacy = new Mock<IFormDialogPrivacyReadbackPolicy>(MockBehavior.Loose);
        privacy.Setup(p => p.IsSpellOutAllowedInConfirmationAsync(It.IsAny<string>())).ReturnsAsync(true);

        var service = SpellingWorkflowServiceTestFactory.Create(
            evaluationTelemetry,
            _speech.Service,
            Parser.Object,
            renderer.Object,
            CreateAnchoredFlow());

        return await service.CaptureSpellingTranscriptAsync(
            CreateTurnContext(InputMode.Spelling, () => privacy.Object),
            initialTranscript,
            90,
            CancellationToken.None);
    }

    public async Task<CharacterAccumulationResult> RunDigitsAsync(string initialTranscript, params (string? Transcript, int? Confidence)[] captures)
    {
        _speech.Enqueue(captures);
        var evaluationTelemetry = new Mock<IEvaluationFormTelemetry>(MockBehavior.Loose).Object;
        var service = AccumulationWorkflowServiceTestFactory.CreateDigits(evaluationTelemetry, _speech.Service, Parser.Object, CreateAnchoredFlow());

        return await service.CaptureDigitsTranscriptAsync(
            CreateTurnContext(InputMode.Digits, () => Mock.Of<IFormDialogPrivacyReadbackPolicy>()),
            initialTranscript,
            90,
            CancellationToken.None);
    }

    public async Task<CharacterAccumulationResult> RunSetAsync(string initialTranscript, params (string? Transcript, int? Confidence)[] captures)
    {
        _speech.Enqueue(captures);
        var evaluationTelemetry = new Mock<IEvaluationFormTelemetry>(MockBehavior.Loose).Object;
        var service = AccumulationWorkflowServiceTestFactory.CreateSet(evaluationTelemetry, _speech.Service, Parser.Object, CreateAnchoredFlow());

        return await service.CaptureSetTranscriptAsync(
            CreateTurnContext(InputMode.Voice, () => Mock.Of<IFormDialogPrivacyReadbackPolicy>()),
            initialTranscript,
            90,
            CancellationToken.None);
    }

    private CharacterAccumulationAnchoredCommandFlow CreateAnchoredFlow()
        => AnchoredCommandFlowTestFactory.CreateForRouter(Router, () => _speech.Service);

    private FormVoiceCommandFieldTurnContext CreateTurnContext(
        InputMode inputMode,
        Func<IFormDialogPrivacyReadbackPolicy> createPrivacyReadbackPolicy)
    {
        var session = AccumulationListeningTurnTestSetup.CreateSession();
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose).Object;
        var stateTracker = AccumulationListeningTurnTestSetup.CreateListeningStateTracker(telemetry, session);
        var autoHelp = AccumulationListeningTurnTestSetup.CreateAutoHelpTracker();
        _focusedField = CreateField(inputMode);

        return FormVoiceCommandFieldTurnContextTestExtensions.CreateTurnContext(
            SpellingWorkflowTestFactory.CreateContext("de", WakeWords),
            _interpreter.Object,
            _focusedField,
            session,
            stateTracker,
            autoHelp,
            createPrivacyReadbackPolicy);
    }
}
