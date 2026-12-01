namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

/// <summary>
/// Erstellt für jeden Zifferneingabeversuch eine Strategie mit eigenem Puffer.
/// </summary>
internal sealed class DigitsAccumulationStrategyFactory
{
    private readonly IFormTranscriptParser _transcriptParser;
    private readonly DigitsWorkflowCommandResolver _commandResolver;
    private readonly DigitsWorkflowCommandActionFlow _commandActionFlow;
    private readonly DigitsWorkflowInputRejectionFlow _inputRejectionFlow;
    private readonly DigitsWorkflowTranscriptCapture _transcriptCapture;

    public DigitsAccumulationStrategyFactory(
        IFormTranscriptParser transcriptParser,
        DigitsWorkflowCommandResolver commandResolver,
        DigitsWorkflowCommandActionFlow commandActionFlow,
        DigitsWorkflowInputRejectionFlow inputRejectionFlow,
        DigitsWorkflowTranscriptCapture transcriptCapture)
    {
        _transcriptParser = transcriptParser ?? throw new ArgumentNullException(nameof(transcriptParser));
        _commandResolver = commandResolver ?? throw new ArgumentNullException(nameof(commandResolver));
        _commandActionFlow = commandActionFlow ?? throw new ArgumentNullException(nameof(commandActionFlow));
        _inputRejectionFlow = inputRejectionFlow ?? throw new ArgumentNullException(nameof(inputRejectionFlow));
        _transcriptCapture = transcriptCapture ?? throw new ArgumentNullException(nameof(transcriptCapture));
    }

    public DigitsAccumulationStrategy Create(int? initialConfidencePercent)
        => new(
            _transcriptParser,
            _commandResolver,
            _commandActionFlow,
            _inputRejectionFlow,
            _transcriptCapture,
            initialConfidencePercent);
}
