namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

/// <summary>
/// Erstellt für jeden Mehrfachauswahlversuch eine Strategie mit eigenem Auswahlpuffer.
/// </summary>
internal sealed class SetAccumulationStrategyFactory
{
    private readonly SetWorkflowCommandResolver _commandResolver;
    private readonly SetWorkflowCommandActionFlow _commandActionFlow;
    private readonly SetWorkflowInputRejectionFlow _inputRejectionFlow;
    private readonly IFormTranscriptParser _transcriptParser;
    private readonly SetWorkflowSpeech _speech;

    public SetAccumulationStrategyFactory(
        SetWorkflowCommandResolver commandResolver,
        SetWorkflowCommandActionFlow commandActionFlow,
        SetWorkflowInputRejectionFlow inputRejectionFlow,
        IFormTranscriptParser transcriptParser,
        IFormVoiceCommandSpeechService speechService)
    {
        _commandResolver = commandResolver ?? throw new ArgumentNullException(nameof(commandResolver));
        _commandActionFlow = commandActionFlow ?? throw new ArgumentNullException(nameof(commandActionFlow));
        _inputRejectionFlow = inputRejectionFlow ?? throw new ArgumentNullException(nameof(inputRejectionFlow));
        _transcriptParser = transcriptParser ?? throw new ArgumentNullException(nameof(transcriptParser));
        _speech = new SetWorkflowSpeech(speechService);
    }

    public SetAccumulationStrategy Create(int? initialConfidencePercent)
        => new(
            _commandResolver,
            _commandActionFlow,
            _inputRejectionFlow,
            _transcriptParser,
            _speech,
            initialConfidencePercent);
}
