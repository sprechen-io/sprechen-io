using Moq;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Speech.TestDoubles;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionCommandFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionHandlerFactory;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionSpeechFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionTestTelemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldInteractionHandlerTests))]
public sealed class FormVoiceCommandFieldInteractionHandlerCommandRoutingTests
{
    [Fact]
    public async Task HandleAsync_WhenSwitchFormCommandHasExplicitPrefix_UsesCanonicalCommandIdForRouting()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = CreateTestSession();

        SetupFieldEntryTelemetry(telemetry, session);
        telemetry
            .Setup(t => t.TrackGlobalCommand(session, It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackAmbiguityResolved(
                session,
                It.IsAny<string>(),
                It.IsAny<string>(),
                CommandSignalClass.Clear,
                It.IsAny<string>(),
                It.IsAny<string>(),
                GlobalCommandIds.SwitchForm));

        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.ForwardConfirmationCaptureToValueCapture();
        SetupValueCapture(speechService, "kommando wechsle zu teil 2");

        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);

        var router = CreateBackToSelectionRouter(GlobalCommandIds.SwitchForm);

        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router.Object);

        var contract = CreateMinimalContract();
        var context = CreateGermanCommandContext(contract);
        var turn = new FormVoiceCommandFieldInteractionTurn(context, telemetry.Object, session);

        var result = await turn.RunAsync(handler);

        Assert.NotNull(result.DialogResult);
        Assert.Equal(VoiceCommandNavigationKind.BackToFormSelection, result.DialogResult.Navigation);

        router.Verify(r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.SwitchForm),
            It.IsAny<FormVoiceCommandGlobalCommandContext>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WhenTextStartsWithOkayAndContainsCommandWord_ExecutesCommand()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = CreateTestSession();

        SetupFieldEntryTelemetry(telemetry, session, "name");
        telemetry
            .Setup(t => t.TrackGlobalCommand(session, GlobalCommandIds.Next));
        telemetry
            .Setup(t => t.TrackAmbiguityResolved(
                session,
                It.IsAny<string>(),
                It.IsAny<string>(),
                CommandSignalClass.Clear,
                It.IsAny<string>(),
                "name",
                GlobalCommandIds.Next));

        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.ForwardConfirmationCaptureToValueCapture();
        SetupValueCapture(speechService, "okay weiter");

        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);

        var router = CreateBackToSelectionRouter(GlobalCommandIds.Next);

        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router.Object);

        var contract = CreateMinimalContract();
        var context = CreateGermanCommandContext(contract);
        var turn = new FormVoiceCommandFieldInteractionTurn(context, telemetry.Object, session);

        var result = await turn.RunAsync(handler);

        Assert.NotNull(result.DialogResult);
        Assert.Equal(VoiceCommandNavigationKind.BackToFormSelection, result.DialogResult.Navigation);

        router.Verify(r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.Next),
            It.IsAny<FormVoiceCommandGlobalCommandContext>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WhenTextContainsCommandWordWithoutOkay_UsesValueCapture()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = CreateTestSession();
        telemetry.Setup(t => t.TrackGlobalCommand(session, "submit"));

        SetupFieldEntryTelemetry(telemetry, session);
        telemetry
            .Setup(t => t.TrackFieldAttempt(session, "name", InputModes.Voice, true, It.IsAny<int?>()));
        // Das Wort „weiter“ bleibt hier ohne Aktivierungswort Teil des Feldwerts und wird als no_command erfasst.
        telemetry
            .Setup(t => t.TrackAmbiguityResolved(
                session,
                "input_vs_command",
                "context_default",
                "no_command",
                "accepted",
                "name",
                It.IsAny<string?>()));

        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.ForwardConfirmationCaptureToValueCapture();
        // Die simulierten Antworten liefern zuerst den Feldwert und bestätigen anschließend dessen Übernahme.
        var transcripts = new Queue<string?>([
            "ich gehe weiter nach hause",
            "übernehmen"
        ]);
        SetupQueuedValueCapture(speechService, transcripts);

        var submissionService = CreateBlockedSubmissionService(session);

        var router = CreateSubmitRouter();

        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router.Object);

        var contract = CreateMinimalContract();
        var context = CreateGermanCommandContext(contract);
        var turn = new FormVoiceCommandFieldInteractionTurn(context, telemetry.Object, session);
        var interpreter = turn.Interpreter;

        var result = await turn.RunAsync(handler);

        Assert.Equal(EvaluationOutcome.Submitted, result.DialogResult?.Outcome);
        Assert.Equal("ich gehe weiter nach hause", (await interpreter.GetValuesSnapshotAsync())["name"]);

        router.Verify(r => r.TryHandleAsync(
                It.Is<CommandId>(c => c.Value != "submit"),
            It.IsAny<FormVoiceCommandGlobalCommandContext>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    // Im wörtlichen Modus wird „weiter“ als Feldwert übernommen und nicht als Navigationsbefehl ausgeführt.
    // Nach der Wertbestätigung liefert der Mock „absenden“; der Router gibt das Abschlussergebnis zurück.
    [Fact]
    public async Task HandleAsync_WhenLiteralModeAndCommandDetected_CapturesCommandWordAsValue()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = CreateTestSession();
        telemetry.Setup(t => t.TrackGlobalCommand(session, "submit"));

        SetupFieldEntryTelemetry(telemetry, session);
        telemetry.Setup(t => t.TrackFieldAttempt(session, "name", InputModes.Literal, true, It.IsAny<int?>()));

        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.ForwardConfirmationCaptureToValueCapture();
        var transcripts = new Queue<string?>([
            "weiter",
            "übernehmen"
        ]);
        SetupQueuedValueCapture(speechService, transcripts);

        var submissionService = CreateBlockedSubmissionService(session);
        var router = CreateSubmitRouter();

        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router.Object);

        var contract = CreateMinimalContract([InputModes.Literal]);
        var context = CreateContext(contract);
        var turn = new FormVoiceCommandFieldInteractionTurn(context, telemetry.Object, session);
        var interpreter = turn.Interpreter;

        var result = await turn.RunAsync(handler);

        Assert.Equal(EvaluationOutcome.Submitted, result.DialogResult?.Outcome);
        Assert.Equal("weiter", (await interpreter.GetValuesSnapshotAsync())["name"]);
        router.Verify(r => r.TryHandleAsync(
                It.Is<CommandId>(c => c.Value != "submit"),
            It.IsAny<FormVoiceCommandGlobalCommandContext>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }
}
