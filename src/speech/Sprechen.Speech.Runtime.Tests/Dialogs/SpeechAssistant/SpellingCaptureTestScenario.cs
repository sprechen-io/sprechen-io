using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SpellingCaptureTestScenario
{
    public static async Task<(
        CharacterAccumulationResult Result,
        FormVoiceCommandContext Context,
        IFormDialogRuntime Interpreter,
        IReadOnlyList<string> AuditoryEvents)> CaptureAsync(
        string sessionId,
        PrivacyClass? privacyClass,
        string initialPrompt,
        SpeechInputAcceptanceFeedback acceptanceFeedback,
        bool allowReadback,
        params (string Text, int ConfidencePercent)[] turns)
    {
        var auditoryEvents = new List<string>();
        var captureBoundary = SpellingListeningCueTestDouble.Create(auditoryEvents);
        var speechClient = new ScriptedSpeechInputClient();

        foreach (var (text, confidencePercent) in turns)
        {
            await speechClient.Script.EnqueueRecordStepAsync(
                _ => Task.FromResult(FormVoiceCommandSpeechServiceFixture.CreateUtterance([])));
            speechClient.Script.EnqueueTranscript(text, confidencePercent);
        }

        await using var recognitionWorker = new SpeechRecognitionWorker(speechClient);
        var speechService = FormVoiceCommandSpeechServiceTestFactory.CreateWithScriptedInput(
            speechClient,
            recognitionWorker,
            new RecordingTextToSpeechPlayer(message => auditoryEvents.Add(message)),
            captureBoundary);
        var context = SpellingFormTestContext.CreateContext(
            privacyClass,
            "en",
            new VoiceDialogSettings { MaxRetries = 0, NoInputTimeoutMs = 100 });

        var initialCapture = await speechService.CaptureTranscriptAsync(
                new FormValueCaptureRequest
                {
                    Prompt = initialPrompt,
                    IsoCode = context.IsoCode,
                    CaptureSettings = context.CaptureSettings.WithInputAcceptanceFeedback(acceptanceFeedback),
                    OnStartListening = () => { },
                    TelemetryContext = null,
                    RecognitionProfile = RecognitionProfile.Spelling,
                    Keyterms = null
                },
                CancellationToken.None);

        var privacy = new Mock<IFormDialogPrivacyReadbackPolicy>(MockBehavior.Strict);
        privacy
            .Setup(policy => policy.IsSpellOutAllowedInConfirmationAsync(It.IsAny<string>()))
            .ReturnsAsync(allowReadback);
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var formTelemetry = new Mock<IEvaluationFormTelemetry>(MockBehavior.Loose);
        var workflow = FormFieldAccumulationTestFactory.CreateSpellingWorkflow(
            speechService,
            formTelemetry.Object,
            FormFieldAccumulationTestFactory.CreateParser(),
            FormFieldAccumulationTestFactory.CreateRenderer());

        var session = new EvaluationSession(sessionId, EvaluationChannel.Voice, "app", "form-1");
        var interpreter = SpellingFormTestContext.CreateInterpreter(context);
        var stateTracker = SpellingFormTestContext.StartFieldListening(telemetry.Object, session);
        var autoHelp = new FormVoiceCommandAutoHelpTracker(
            context.VoiceSettings,
            Mock.Of<IFormVoiceCommandPromptService>(),
            stateTracker,
            interpreter,
            context.IsoCode);

        var result = await workflow.CaptureSpellingTranscriptAsync(
            new FormVoiceCommandFieldTurnContext(
                context,
                interpreter,
                await interpreter.GetFocusedFieldAsync(),
                session,
                stateTracker,
                FormVoiceCommandFieldTurnTestSetup.CreateDefaultFeedback(autoHelp),
                privacy.Object),
            initialCapture.Transcript!,
            initialCapture.SttConfidencePercent,
            CancellationToken.None);

        return (result, context, interpreter, auditoryEvents);
    }
}
