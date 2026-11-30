using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Speech.TestDoubles;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionCommandFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionHandlerFactory;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionSpeechFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionTestTelemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldInteractionHandlerTests))]
public sealed class FormVoiceCommandFieldInteractionHandlerConfirmationTests
{
    [Fact]
    public async Task HandleAsync_WhenSpellingInputMode_UsesCanonicalSpellingInConfirmation()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = CreateTestSession();
        telemetry.Setup(t => t.TrackGlobalCommand(session, "submit"));

        SetupFieldEntryTelemetry(telemetry, session, "name");
        telemetry
            .Setup(t => t.TrackFieldAttempt(session, "name", InputModes.Spelling, true, It.IsAny<int?>()));
        telemetry
            .Setup(t => t.TrackAmbiguityResolved(
                session,
                It.IsAny<string>(),
                It.IsAny<string>(),
                CommandSignalClass.NoCommand,
                It.IsAny<string>(),
                "name",
                It.IsAny<string?>()));

        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.ForwardConfirmationCaptureToValueCapture();
        speechService.ForwardSingleAttemptCaptureToValueCapture();
        // Auf das Buchstabieren folgen zwei leere Antworten: Die erste führt zur Rückfrage, die zweite beendet das Sammeln.
        // Danach bestätigt „übernehmen“ den Wert.
        var transcripts = new Queue<string?>([
            "a wie anton b wie berta drei",
            null,
            null,
            "übernehmen"
        ]);
        SetupQueuedValueCapture(speechService, transcripts);
        // Der Mock erlaubt die Rückfrage nach der ersten leeren Antwort.
        speechService
            .Setup(s => s.SpeakSafeAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var submissionService = CreateBlockedSubmissionService(session);

        var router = CreateSubmitRouter();

        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router.Object);

        var contract = CreateMinimalContract([InputModes.Spelling]);
        var context = CreateGermanCommandContext(contract);
        var turn = new FormVoiceCommandFieldInteractionTurn(context, telemetry.Object, session);

        var result = await turn.RunAsync(handler);

        Assert.Equal(EvaluationOutcome.Submitted, result.DialogResult?.Outcome);

        telemetry.Verify(t => t.TrackFieldAttempt(session, "name", InputModes.Spelling, true, It.IsAny<int?>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WhenConfirmationActionIsEdit_RequestsCorrectionAndKeepsFieldFocus()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = CreateTestSession();

        SetupFieldEntryTelemetry(telemetry, session);
        telemetry.Setup(t => t.TrackFieldAttempt(session, "name", InputModes.Voice, true, It.IsAny<int?>()));
        telemetry.Setup(t => t.TrackRepairAttempt(session, "name", "manual_correction"));
        telemetry.Setup(t => t.TrackAmbiguityResolved(
            session,
            It.IsAny<string>(),
            It.IsAny<string>(),
            CommandSignalClass.NoCommand,
            It.IsAny<string>(),
            "name",
            It.IsAny<string?>()));

        var transcripts = new Queue<string?>([
            "Max",
            "ändern"
        ]);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.ForwardConfirmationCaptureToValueCapture();
        SetupQueuedValueCapture(speechService, transcripts);
        speechService
            .Setup(s => s.SpeakSafeAsync(
                FormInputFeedbackPromptBuilder.GetCorrectionRequestedPrompt("de"),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var router = CreateSubmitRouter();
        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router.Object);

        var contract = CreateMinimalContract();
        var context = CreateContext(contract);
        var turn = new FormVoiceCommandFieldInteractionTurn(context, telemetry.Object, session);
        var interpreter = turn.Interpreter;

        var result = await turn.RunAsync(handler);

        Assert.Null(result.DialogResult);
        Assert.Equal("Max", (await interpreter.GetValuesSnapshotAsync())["name"]);
        submissionService.Verify(s => s.TrySubmitAsync(
            It.IsAny<IFormDialogRuntime>(),
            It.IsAny<FormContract>(),
            It.IsAny<EvaluationSession>(),
            It.IsAny<string>(),
            It.IsAny<VoiceDialogSettings>(),
            It.IsAny<IFormVoiceCommandDialogStateTracker>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_WhenDigitsModeUsesCorrectionCommands_AppliesEditedDigits()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = CreateTestSession();
        telemetry.Setup(t => t.TrackGlobalCommand(session, "submit"));

        SetupFieldEntryTelemetry(telemetry, session);
        telemetry.Setup(t => t.TrackFieldAttempt(session, "name", InputModes.Digits, true, It.IsAny<int?>()));
        telemetry.Setup(t => t.TrackRepairAttempt(session, "name", It.IsAny<string>()));

        var transcripts = new Queue<string?>([
            "eins zwei drei",
            "letzte Ziffer löschen",
            "vier",
            "weiter",
            "übernehmen"
        ]);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.ForwardConfirmationCaptureToValueCapture();
        speechService.ForwardSingleAttemptCaptureToValueCapture();
        SetupQueuedValueCapture(speechService, transcripts);
        speechService
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var submissionService = CreateBlockedSubmissionService(session);

        var router = CreateSubmitRouter();
        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router.Object);

        var contract = CreateMinimalContract([InputModes.Digits], formatHint: "phone");
        var context = CreateContext(contract);
        var turn = new FormVoiceCommandFieldInteractionTurn(context, telemetry.Object, session);
        var interpreter = turn.Interpreter;

        var result = await turn.RunAsync(handler);

        Assert.Equal(EvaluationOutcome.Submitted, result.DialogResult?.Outcome);
        Assert.Equal("124", (await interpreter.GetValuesSnapshotAsync())["name"]);
    }
}
