using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class SetAccumulationStrategyTestFixture
{
    internal static readonly ImmutableArray<FormChoiceOption> ContactOptions =
    [
        new FormChoiceOption("email", "E-Mail"),
        new FormChoiceOption("phone", "Telefon"),
        new FormChoiceOption("sms", "SMS"),
    ];

    internal static readonly (string? Transcript, int? Confidence) Silence = (null, null);

    /// <summary>
    /// Kennzeichnet einen simulierten Erkennungsausfall, den der Ablauf anders
    /// als die durch <see cref="Silence"/> dargestellte stille Aufnahme behandelt.
    /// </summary>
    internal static readonly (string? Transcript, int? Confidence) RecognizerFault = ("__fault__", null);

    internal static Queue<(string? Transcript, int? Confidence)> Captures(
        params (string? Transcript, int? Confidence)[] steps)
        => new(steps);

    internal static async Task<(
        CharacterAccumulationResult Result,
        List<string> Spoken,
        List<string> CapturePrompts,
        Mock<IEvaluationFormTelemetry> FormTelemetry,
        Mock<IFormVoiceCommandPromptService> HelpPromptService)> RunAsync(
        Queue<(string? Transcript, int? Confidence)> captures,
        string initialTranscript,
        int? initialConfidence,
        bool useRealParser = false,
        int? minSelected = 1,
        string isoCode = "de",
        ImmutableArray<FormChoiceOption>? options = null)
    {
        var effectiveOptions = options ?? ContactOptions;
        var spoken = new List<string>();
        var capturePrompts = new List<string>();
        var formTelemetry = new Mock<IEvaluationFormTelemetry>(MockBehavior.Loose);

        // Der echte Parser prüft die Zerlegung zusammengesetzter Transkripte.
        // Der Mock erkennt dagegen ausschließlich vollständige Optionscodes.
        var effectiveParser = useRealParser
            ? new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver())
            : SetTranscriptCaptureTestSetup.CreateChoiceParser(effectiveOptions);

        var speech = SetTranscriptCaptureTestSetup.CreateSpeech((prompt, onStartListening, _) =>
        {
            capturePrompts.Add(prompt);
            onStartListening();
            var (transcript, confidence) = captures.Dequeue();
            if (transcript == RecognizerFault.Transcript)
            {
                return Task.FromException<SpeechCaptureResult>(new SpeechCaptureStreamStalledException());
            }

            return transcript is null
                ? Task.FromException<SpeechCaptureResult>(new NoSpeechDetectedException())
                : Task.FromResult(new SpeechCaptureResult(transcript, confidence));
        });
        speech
            .Setup(s => s.SpeakSafeAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, VoiceDialogSettings, CancellationToken>((text, _, _, _) =>
            {
                spoken.Add(text);
                return Task.CompletedTask;
            });

        var service = AccumulationWorkflowServiceTestFactory.CreateSet(formTelemetry.Object, speech.Object, effectiveParser);

        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose).Object;
        var helpPromptService = new Mock<IFormVoiceCommandPromptService>(MockBehavior.Loose);
        var autoHelp = new FormVoiceCommandAutoHelpTracker(
            new VoiceDialogSettings(),
            helpPromptService.Object,
            new Mock<IFormVoiceCommandDialogStateTracker>().Object,
            new Mock<IFormDialogRuntime>(MockBehavior.Loose).Object,
            isoCode);

        var result = await service.CaptureSetTranscriptAsync(
            CreateListeningTurnContext(isoCode, minSelected, effectiveOptions, session, telemetry, autoHelp),
            initialTranscript,
            initialConfidence,
            CancellationToken.None);

        return (result, spoken, capturePrompts, formTelemetry, helpPromptService);
    }

    internal static FormVoiceCommandFieldTurnContext CreateListeningTurnContext(
        string isoCode,
        int? minSelected,
        ImmutableArray<FormChoiceOption> options,
        EvaluationSession session,
        IEvaluationTelemetry telemetry,
        FormVoiceCommandAutoHelpTracker autoHelp)
        => new(
            SpellingWorkflowTestFactory.CreateContext(isoCode),
            new Mock<IFormDialogRuntime>(MockBehavior.Loose).Object,
            SetTranscriptCaptureTestSetup.CreateSetField(minSelected, options),
            session,
            ArmFieldLoop(new FormVoiceCommandStateTracker(telemetry, session)),
            new FormVoiceCommandFieldFeedback(autoHelp, new FormVoiceCommandUnrecognizedInputEscalationPolicy()),
            Mock.Of<IFormDialogPrivacyReadbackPolicy>());

    private static FormVoiceCommandStateTracker ArmFieldLoop(FormVoiceCommandStateTracker tracker)
    {
        tracker.BeginFieldPrompt("main");
        tracker.BeginListening();
        return tracker;
    }
}
