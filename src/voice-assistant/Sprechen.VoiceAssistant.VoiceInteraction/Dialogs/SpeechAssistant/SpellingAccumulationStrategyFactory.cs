using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

/// <summary>
/// Erstellt pro Buchstabierversuch eine Strategie mit eigenem Puffer und
/// bindet die Wiedergabe an die Datenschutzregeln des Felds.
/// </summary>
internal sealed class SpellingAccumulationStrategyFactory
{
    private readonly SpellingWorkflowCommandResolver _commandResolver;
    private readonly IFormTranscriptParser _transcriptParser;
    private readonly IFormVoiceCommandSpeechService _speechService;
    private readonly SpellingWorkflowCommandActionFlow _commandActionFlow;
    private readonly SpellingWorkflowInputRejectionFlow _inputRejectionFlow;
    private readonly IPhoneticSpellOutRenderer _phoneticSpellOutRenderer;

    public SpellingAccumulationStrategyFactory(
        SpellingWorkflowCommandResolver commandResolver,
        IFormTranscriptParser transcriptParser,
        IFormVoiceCommandSpeechService speechService,
        SpellingWorkflowCommandActionFlow commandActionFlow,
        SpellingWorkflowInputRejectionFlow inputRejectionFlow,
        IPhoneticSpellOutRenderer phoneticSpellOutRenderer)
    {
        _commandResolver = commandResolver ?? throw new ArgumentNullException(nameof(commandResolver));
        _transcriptParser = transcriptParser ?? throw new ArgumentNullException(nameof(transcriptParser));
        _speechService = speechService ?? throw new ArgumentNullException(nameof(speechService));
        _commandActionFlow = commandActionFlow ?? throw new ArgumentNullException(nameof(commandActionFlow));
        _inputRejectionFlow = inputRejectionFlow ?? throw new ArgumentNullException(nameof(inputRejectionFlow));
        _phoneticSpellOutRenderer = phoneticSpellOutRenderer ?? throw new ArgumentNullException(nameof(phoneticSpellOutRenderer));
    }

    public SpellingAccumulationStrategy Create(
        IFormDialogPrivacyReadbackPolicy privacyReadbackPolicy,
        bool spellOutAllowed,
        IDialogDecisionSink decisionSink,
        int? initialConfidencePercent)
    {
        var blockReadback = new SpellingBlockReadback(_speechService, privacyReadbackPolicy, _phoneticSpellOutRenderer);
        var inputAcceptanceFeedback = spellOutAllowed
            ? SpeechInputAcceptanceFeedback.PostInterpretation
            : SpeechInputAcceptanceFeedback.CueFree;

        return new SpellingAccumulationStrategy(
            new SpellingWorkflowCommandTurn(_commandResolver, _commandActionFlow, decisionSink),
            _transcriptParser,
            new SpellingWorkflowSpeech(_speechService, inputAcceptanceFeedback),
            _inputRejectionFlow,
            blockReadback,
            initialConfidencePercent);
    }
}
