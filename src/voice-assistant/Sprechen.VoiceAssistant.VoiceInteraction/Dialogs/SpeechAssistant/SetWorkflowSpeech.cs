namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

/// <summary>
/// Erstellt die Aufnahme- und Auswahlansagen der Mengeneingabe. Die Auswahl
/// stammt aus dem Puffer des Aufrufs. Eine Folgeaufnahme umfasst genau einen Versuch.
/// </summary>
internal sealed class SetWorkflowSpeech
{
    private readonly IFormVoiceCommandSpeechService _speechService;
    private readonly SetKeytermVocabulary _keyterms = new();

    public SetWorkflowSpeech(IFormVoiceCommandSpeechService speechService)
    {
        _speechService = speechService ?? throw new ArgumentNullException(nameof(speechService));
    }

    public Task<SpeechCaptureResult> CaptureAsync(
        CharacterAccumulationContext context,
        SetWorkflowBuffer buffer,
        CancellationToken cancellationToken)
    {
        var prompt = BuildLoopPrompt(context, buffer);
        var telemetryContext = new SpeechCaptureTelemetryContext(context.Session);
        var recognitionProfile = RecognitionProfilePolicy.Resolve(InputMode.Voice);
        var keyterms = _keyterms.CreateCaptureKeyterms(context.Context, context.Field.Options);

        return _speechService.CaptureTranscriptSingleAttemptAsync(
            new FormValueCaptureRequest
            {
                Prompt = prompt,
                IsoCode = context.Context.IsoCode,
                CaptureSettings = context.Context.CaptureSettings,
                OnStartListening = context.StateTracker.BeginListening,
                TelemetryContext = telemetryContext,
                RecognitionProfile = recognitionProfile,
                Keyterms = keyterms
            },
            cancellationToken);
    }

    public Task AnnounceSelectionAsync(
        CharacterAccumulationContext context,
        SetWorkflowBuffer buffer,
        CancellationToken cancellationToken)
        => _speechService.SpeakSafeAsync(
            BuildLoopPrompt(context, buffer),
            context.Context.IsoCode,
            context.Context.VoiceSettings,
            cancellationToken);

    public Task AnnounceRecognizerUnavailableAsync(
        FormVoiceCommandContext context,
        CancellationToken cancellationToken)
        => CharacterAccumulationRecognizerUnavailableAnnouncement.SpeakAsync(
            _speechService,
            context,
            cancellationToken);

    private static string BuildLoopPrompt(CharacterAccumulationContext context, SetWorkflowBuffer buffer)
    {
        var options = context.Field.Options;
        return buffer.HasContent
            ? FormSetWorkflowPromptBuilder.GetSetSelectionConfirmPrompt(
                context.Context.Contract,
                context.Context.IsoCode,
                context.Field.Label,
                buffer.GetSpokenSelection(options),
                context.Context.VoiceSettings.GetPolitenessLevel())
            : FormSetWorkflowPromptBuilder.GetSetNoneSelectedYetPrompt(
                context.Context.Contract,
                context.Context.IsoCode,
                options.IsDefaultOrEmpty ? string.Empty : options[0].DisplayName,
                context.Context.VoiceSettings.GetPolitenessLevel());
    }
}
