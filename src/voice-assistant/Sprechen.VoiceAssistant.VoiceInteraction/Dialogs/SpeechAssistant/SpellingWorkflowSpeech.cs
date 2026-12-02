using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

/// <summary>
/// Steuert Aufnahme und Fortsetzungsansagen eines Buchstabierversuchs.
/// </summary>
internal sealed class SpellingWorkflowSpeech
{
    private readonly IFormVoiceCommandSpeechService _speechService;
    private readonly SpellingKeytermVocabulary _keyterms = new();
    private readonly SpeechInputAcceptanceFeedback _inputAcceptanceFeedback;

    // Nach der Fortsetzungsansage bei Stille den nächsten Aufnahmehinweis auslassen.
    private bool _suppressNextCapturePrompt;

    public SpellingWorkflowSpeech(
        IFormVoiceCommandSpeechService speechService,
        SpeechInputAcceptanceFeedback inputAcceptanceFeedback)
    {
        _speechService = speechService ?? throw new ArgumentNullException(nameof(speechService));
        if (inputAcceptanceFeedback is not SpeechInputAcceptanceFeedback.PostInterpretation
            and not SpeechInputAcceptanceFeedback.CueFree)
        {
            throw new ArgumentOutOfRangeException(
                nameof(inputAcceptanceFeedback),
                inputAcceptanceFeedback,
                "Spelling capture feedback must be owned by post-interpretation readback or be cue-free.");
        }

        _inputAcceptanceFeedback = inputAcceptanceFeedback;
    }

    private bool IsCueFree => _inputAcceptanceFeedback == SpeechInputAcceptanceFeedback.CueFree;

    public Task<SpeechCaptureResult> CaptureAsync(
        CharacterAccumulationContext context,
        SpellingWorkflowBuffer buffer,
        CancellationToken cancellationToken)
    {
        var voiceContext = context.Context;
        var captureSettings = voiceContext.CaptureSettings.WithInputAcceptanceFeedback(_inputAcceptanceFeedback);
        if (IsCueFree || _suppressNextCapturePrompt)
        {
            captureSettings = captureSettings.WithPromptPresentation(SpeechCapturePromptPresentation.ListeningCueOnly);
        }

        _suppressNextCapturePrompt = false;

        var prompt = FormSpellingEntryPrompts.GetSpellingWorkflowPrompt(
            new FormPromptContext(voiceContext.Contract, voiceContext.IsoCode, voiceContext.VoiceSettings.GetPolitenessLevel()),
            buffer.GetValue());
        Action onStartListening = context.StateTracker.BeginListening;
        var telemetryContext = new SpeechCaptureTelemetryContext(context.Session);
        var recognitionProfile = RecognitionProfilePolicy.Resolve(InputMode.Spelling);
        // Schlüsselbegriffe sind Erkennungshinweise. Erwartete Feldwerte gehören nicht dazu.
        var keyterms = new SpeechKeyterms(
            _keyterms.GetKeyterms(
                voiceContext.Contract,
                voiceContext.IsoCode,
                voiceContext.VoiceSettings.GetPolitenessLevel()),
            KeytermComposition.WithoutServerBase);

        return _speechService.CaptureTranscriptSingleAttemptAsync(
            new FormValueCaptureRequest
            {
                Prompt = prompt,
                IsoCode = voiceContext.IsoCode,
                CaptureSettings = captureSettings,
                OnStartListening = onStartListening,
                TelemetryContext = telemetryContext,
                RecognitionProfile = recognitionProfile,
                Keyterms = keyterms
            },
            cancellationToken);
    }

    public Task AnnounceAcceptedBlockAsync(FormVoiceCommandContext context, CancellationToken cancellationToken)
        => IsCueFree ? SpeakContinueOrDoneAsync(context, cancellationToken) : Task.CompletedTask;

    public Task AnnounceContinueOrDoneAsync(FormVoiceCommandContext context, CancellationToken cancellationToken)
    {
        _suppressNextCapturePrompt = true;
        return SpeakContinueOrDoneAsync(context, cancellationToken);
    }

    public Task AnnounceRecognizerUnavailableAsync(FormVoiceCommandContext context, CancellationToken cancellationToken)
        => CharacterAccumulationRecognizerUnavailableAnnouncement.SpeakAsync(_speechService, context, cancellationToken);

    private Task SpeakContinueOrDoneAsync(FormVoiceCommandContext context, CancellationToken cancellationToken)
    {
        var prompt = IsCueFree
            ? FormSpellingEntryPrompts.GetSpellingContinueOrDoneProtectedPrompt(
                context.Contract,
                context.IsoCode,
                context.VoiceSettings.GetPolitenessLevel())
            : FormSpellingEntryPrompts.GetSpellingContinueOrDonePrompt(
                new FormPromptContext(context.Contract, context.IsoCode, context.VoiceSettings.GetPolitenessLevel()));
        return _speechService.SpeakSafeAsync(prompt, context.IsoCode, context.VoiceSettings, cancellationToken);
    }
}
