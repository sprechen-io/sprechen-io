using Sprechen.Speech.TestDoubles;
using Moq;
using System.Collections.Immutable;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormSurfaces;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionHandlerFactory;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldInteractionHandlerTests))]
public sealed class FormVoiceCommandFieldInteractionHandlerTests
{
    [Fact]
    public async Task HandleAsync_WhenEnteringFieldGroupWithVoiceSummary_SpeaksTitleIntroThenVoiceSummaryBeforeCapture()
    {
        await AssertFieldGroupEntryAsync("Orientierung fuer Hauptgruppe");
    }

    [Fact]
    public async Task HandleAsync_WhenEnteringFieldGroupWithoutVoiceSummary_AnnouncesTitleIntroBeforeCapture()
    {
        await AssertFieldGroupEntryAsync(null);
    }

    [Fact]
    public async Task HandleAsync_WhenEnteringGuidancePairGroup_SpeaksGroupIntroThenNamePromptWithGuidance()
    {
        // Der Gruppentitel wird separat angefordert. Der Text vor der Aufnahme enthält anschließend die Anleitung; das schreibgeschützte Feld erhält keinen Eingabefokus.
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");

        telemetry.Setup(t => t.TrackStateEntry(session, It.IsAny<string>()));
        telemetry.Setup(t => t.TrackFieldFocus(session, "nameField"));
        telemetry.Setup(t => t.TrackStatusSnapshot(session, It.IsAny<EvaluationFormStatusSnapshot>()));
        telemetry.Setup(t => t.TrackFieldAndGroupStatus(session, It.IsAny<EvaluationDetailedFormStatus>()));
        telemetry.Setup(t => t.TrackGlobalCommand(session, GlobalCommandIds.Next));
        telemetry.Setup(t => t.TrackAmbiguityResolved(
            session,
            It.IsAny<string>(),
            It.IsAny<string>(),
            CommandSignalClass.Clear,
            It.IsAny<string>(),
            "nameField",
            GlobalCommandIds.Next));

        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var sequence = new MockSequence();
        speechService.InSequence(sequence)
            .Setup(s => s.SpeakSafeAsync(
                "Feldgruppe Schritt 1: Vorname.",
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        speechService.InSequence(sequence)
            .Setup(s => s.CaptureTranscriptAsync(
                It.Is<string>(prompt => prompt.EndsWith("Zur Information. Vorname. Der vorgegebene Wert lautet: Marta. ist Marta", StringComparison.Ordinal)),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, RecognitionProfile, SpeechKeyterms?, CancellationToken>((_, _, _, onStartListening, _, _, _, _) =>
            {
                onStartListening();
                return Task.FromResult<SpeechCaptureResult>(new SpeechCaptureResult("okay weiter", null));
            });

        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var expectedResult = VoiceCommandDialogResult.BackToFormSelection(
            "app",
            "current",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));

        var router = CreateSubmitRouter();
        router
            .Setup(r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.Next),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router.Object);

        var contract = CreateGuidedNamePairContract();
        var interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: "de",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));
        var context = CreateContext(contract) with
        {
            FormProjection = new FormSurfaceDefinition(
                "name",
                new Dictionary<string, FormSurfaceFieldGroupInfo>(StringComparer.OrdinalIgnoreCase)
                {
                    ["name"] = new("name", title: "Schritt 1: Vorname")
                },
                [])
        };

        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);
        var autoHelp = CreateStrictAutoHelpTracker(context, stateTracker, interpreter);

        var field = await interpreter.GetFocusedFieldAsync();

        // Schon vor dem Aufruf liegt der Fokus auf dem bearbeitbaren Namensfeld.
        Assert.Equal("nameField", field.FieldId);

        var result = await handler.HandleAsync(
            context,
            interpreter,
            field,
            session,
            stateTracker,
            autoHelp,
            CancellationToken.None);

        Assert.NotNull(result.DialogResult);
        Assert.Equal(VoiceCommandNavigationKind.BackToFormSelection, result.DialogResult.Navigation);
        telemetry.Verify(t => t.TrackFieldFocus(session, "guidanceNameField"), Times.Never);
        speechService.VerifyAll();
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public async Task HandleAsync_DeniedGuidedEntry_AnnouncesBeforeEveryDeniedOutcome(bool keyboardMode, bool canMoveNext)
    {
        const string guidance = "Zur Information. Vorname. Der vorgegebene Wert lautet: Marta. ist Marta";
        var contract = canMoveNext ? CreateTwoGuidedGroupsContract() : CreateGuidedNamePairContract();
        if (!keyboardMode)
        {
            var variable = contract.Variables.Single(v => v.VariableId.Value == "name");
            variable.PrivacyClass = PrivacyClass.Secret;
            variable.SensitiveDataPolicy = new SensitiveDataPolicy { SilentInputFallback = SensitiveDataPolicyDefaults.SilentInputFallbackKeyboard };
        }
        var interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);
        if (keyboardMode)
            Assert.True(await interpreter.TrySetFocusedFieldInputModeAsync(InputModes.Keyboard));
        var output = new List<(string Kind, string Text)>();
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.Setup(x => x.SpeakSafeAsync(It.IsAny<string>(), "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, VoiceDialogSettings, CancellationToken>((text, _, _, _) => output.Add(("announcement", text)))
            .Returns(Task.CompletedTask);
        speechService.Setup(x => x.CaptureConfirmationTranscriptAsync(It.IsAny<string>(), "de", It.IsAny<FormVoiceCommandCaptureSettings>(), It.IsAny<Action>(), It.IsAny<SpeechCaptureTelemetryContext?>(), It.IsAny<SpeechKeyterms?>(), It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, SpeechKeyterms?, CancellationToken>((prompt, _, _, onStartListening, _, _, _) =>
            {
                output.Add(("command-capture", prompt));
                onStartListening();
                return Task.FromResult(new SpeechCaptureResult(null, null));
            });
        var telemetry = Mock.Of<IEvaluationTelemetry>();
        var handler = CreateFieldInteractionHandler(telemetry, speechService.Object, Mock.Of<IFormVoiceCommandSubmissionService>(), Mock.Of<IFormVoiceCommandGlobalCommandRouter>());
        var context = CreateContext(contract);
        var session = new EvaluationSession("denied-guidance", EvaluationChannel.Voice, "app", "current");
        var stateTracker = new FormVoiceCommandStateTracker(telemetry, session);
        var autoHelp = new FormVoiceCommandAutoHelpTracker(context.VoiceSettings, Mock.Of<IFormVoiceCommandPromptService>(), stateTracker, interpreter, "de");

        await handler.HandleAsync(context, interpreter, await interpreter.GetFocusedFieldAsync(), session, stateTracker, autoHelp, CancellationToken.None);

        var guidanceIndex = output.FindIndex(item => item.Text == guidance);
        Assert.True(guidanceIndex >= 0);
        Assert.Single(output, item => item.Text == guidance);
        var deniedOutputIndex = keyboardMode
            ? output.FindIndex(item => item.Kind == "command-capture")
            : output.FindIndex(item => item.Text == FormInputFeedbackPromptBuilder.GetVoiceInputForbiddenPrompt("de", "die Tastatur"));
        Assert.True(deniedOutputIndex > guidanceIndex);
        Assert.Equal(canMoveNext ? 0 : 1, output.Count(item => item.Kind == "command-capture"));
        Assert.Equal(canMoveNext ? "nextField" : "nameField", (await interpreter.GetFocusedFieldAsync()).FieldId);
        Assert.False((await interpreter.GetValuesSnapshotAsync()).ContainsKey("name"));
        Assert.True(await interpreter.TrySetFocusToFieldIdAsync("nameField"));
        output.Clear();

        await handler.HandleAsync(context, interpreter, await interpreter.GetFocusedFieldAsync(), session, stateTracker, autoHelp, CancellationToken.None);

        Assert.DoesNotContain(output, item => item.Text == guidance);
        speechService.Verify(x => x.CaptureTranscriptAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<FormVoiceCommandCaptureSettings>(), It.IsAny<Action>(), It.IsAny<SpeechCaptureTelemetryContext?>(), It.IsAny<RecognitionProfile>(), It.IsAny<SpeechKeyterms?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_WhenSwitchFormCommandHasExplicitPrefix_UsesCanonicalCommandIdForRouting()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");

        telemetry
            .Setup(t => t.TrackStateEntry(session, It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackFieldFocus(session, It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackStatusSnapshot(session, It.IsAny<EvaluationFormStatusSnapshot>()));
        telemetry
            .Setup(t => t.TrackFieldAndGroupStatus(session, It.IsAny<EvaluationDetailedFormStatus>()));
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
        speechService
            .Setup(s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, RecognitionProfile, SpeechKeyterms?, CancellationToken>((_, _, _, onStartListening, _, _, _, _) =>
            {
                onStartListening();
                return Task.FromResult<SpeechCaptureResult>(new SpeechCaptureResult("kommando wechsle zu teil 2", null));
            });

        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);

        var expectedResult = VoiceCommandDialogResult.BackToFormSelection(
            "app",
            "current",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));

        var router = CreateSubmitRouter();
        router
            .Setup(r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.SwitchForm),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router.Object);

        var contract = CreateMinimalContract();
        var interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: "de",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));

        var context = CreateGermanCommandContext(contract);

        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);
        var autoHelp = CreateStrictAutoHelpTracker(context, stateTracker, interpreter);

        var field = (await interpreter.GetFocusedFieldAsync());

        var result = await handler.HandleAsync(
            context,
            interpreter,
            field,
            session,
            stateTracker,
            autoHelp,
            CancellationToken.None);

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
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");

        telemetry
            .Setup(t => t.TrackStateEntry(session, It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackFieldFocus(session, "name"));
        telemetry
            .Setup(t => t.TrackStatusSnapshot(session, It.IsAny<EvaluationFormStatusSnapshot>()));
        telemetry
            .Setup(t => t.TrackFieldAndGroupStatus(session, It.IsAny<EvaluationDetailedFormStatus>()));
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
        speechService
            .Setup(s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, RecognitionProfile, SpeechKeyterms?, CancellationToken>((_, _, _, onStartListening, _, _, _, _) =>
            {
                onStartListening();
                return Task.FromResult<SpeechCaptureResult>(new SpeechCaptureResult("okay weiter", null));
            });

        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);

        var expectedResult = VoiceCommandDialogResult.BackToFormSelection(
            "app",
            "current",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));

        var router = CreateSubmitRouter();
        router
            .Setup(r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.Next),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router.Object);

        var contract = CreateMinimalContract();
        var interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: "de",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));

        var context = CreateGermanCommandContext(contract);

        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);
        var autoHelp = CreateStrictAutoHelpTracker(context, stateTracker, interpreter);

        var field = (await interpreter.GetFocusedFieldAsync());

        var result = await handler.HandleAsync(
            context,
            interpreter,
            field,
            session,
            stateTracker,
            autoHelp,
            CancellationToken.None);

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
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        telemetry.Setup(t => t.TrackGlobalCommand(session, "submit"));

        telemetry
            .Setup(t => t.TrackStateEntry(session, It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackFieldFocus(session, It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackStatusSnapshot(session, It.IsAny<EvaluationFormStatusSnapshot>()));
        telemetry
            .Setup(t => t.TrackFieldAndGroupStatus(session, It.IsAny<EvaluationDetailedFormStatus>()));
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
        var interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: "de",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));

        var context = CreateGermanCommandContext(contract);

        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);
        var autoHelp = CreateStrictAutoHelpTracker(context, stateTracker, interpreter);

        var field = (await interpreter.GetFocusedFieldAsync());

        var result = await handler.HandleAsync(
            context,
            interpreter,
            field,
            session,
            stateTracker,
            autoHelp,
            CancellationToken.None);

        Assert.Equal(EvaluationOutcome.Submitted, result.DialogResult?.Outcome);
        Assert.Equal("ich gehe weiter nach hause", (await interpreter.GetValuesSnapshotAsync())["name"]);

        router.Verify(r => r.TryHandleAsync(
                It.Is<CommandId>(c => c.Value != "submit"),
            It.IsAny<FormVoiceCommandGlobalCommandContext>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_WhenSpellingInputMode_UsesCanonicalSpellingInConfirmation()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        telemetry.Setup(t => t.TrackGlobalCommand(session, "submit"));

        telemetry
            .Setup(t => t.TrackStateEntry(session, It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackFieldFocus(session, "name"));
        telemetry
            .Setup(t => t.TrackStatusSnapshot(session, It.IsAny<EvaluationFormStatusSnapshot>()));
        telemetry
            .Setup(t => t.TrackFieldAndGroupStatus(session, It.IsAny<EvaluationDetailedFormStatus>()));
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
        var interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: "de",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));

        var context = CreateGermanCommandContext(contract);

        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);
        var autoHelp = CreateStrictAutoHelpTracker(context, stateTracker, interpreter);

        var field = (await interpreter.GetFocusedFieldAsync());

        var result = await handler.HandleAsync(
            context,
            interpreter,
            field,
            session,
            stateTracker,
            autoHelp,
            CancellationToken.None);

        Assert.Equal(EvaluationOutcome.Submitted, result.DialogResult?.Outcome);

        telemetry.Verify(t => t.TrackFieldAttempt(session, "name", InputModes.Spelling, true, It.IsAny<int?>()), Times.Once);
    }

    // Im wörtlichen Modus wird „weiter“ als Feldwert übernommen und nicht als Navigationsbefehl ausgeführt.
    // Nach der Wertbestätigung liefert der Mock „absenden“; der Router gibt das Abschlussergebnis zurück.
    [Fact]
    public async Task HandleAsync_WhenLiteralModeAndCommandDetected_CapturesCommandWordAsValue()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        telemetry.Setup(t => t.TrackGlobalCommand(session, "submit"));

        telemetry.Setup(t => t.TrackStateEntry(session, It.IsAny<string>()));
        telemetry.Setup(t => t.TrackFieldFocus(session, It.IsAny<string>()));
        telemetry.Setup(t => t.TrackStatusSnapshot(session, It.IsAny<EvaluationFormStatusSnapshot>()));
        telemetry.Setup(t => t.TrackFieldAndGroupStatus(session, It.IsAny<EvaluationDetailedFormStatus>()));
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
        var interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: "de",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));

        var context = CreateContext(contract);
        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);
        var autoHelp = CreateStrictAutoHelpTracker(context, stateTracker, interpreter);

        var field = (await interpreter.GetFocusedFieldAsync());

        var result = await handler.HandleAsync(
            context,
            interpreter,
            field,
            session,
            stateTracker,
            autoHelp,
            CancellationToken.None);

        Assert.Equal(EvaluationOutcome.Submitted, result.DialogResult?.Outcome);
        Assert.Equal("weiter", (await interpreter.GetValuesSnapshotAsync())["name"]);
        router.Verify(r => r.TryHandleAsync(
                It.Is<CommandId>(c => c.Value != "submit"),
            It.IsAny<FormVoiceCommandGlobalCommandContext>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_WhenKeyboardModeParkExecutesVoiceCommand_KeepsFocusAndContinues()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(s => s.CaptureConfirmationTranscriptAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, SpeechKeyterms?, CancellationToken>((_, _, _, onStartListening, _, _, _) =>
            {
                onStartListening();
                return Task.FromResult<SpeechCaptureResult>(new SpeechCaptureResult("befehl spracheingabe", null));
            });
        speechService
            .Setup(s => s.SpeakSafeAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var router = new FormVoiceCommandGlobalCommandRouter(
            [new FormVoiceCommandInputModeHandler(telemetry.Object, speechService.Object)]);
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router);

        var contract = CreateMinimalContract();
        var interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: "de",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));
        Assert.True(await interpreter.TrySetFocusedFieldInputModeAsync(InputModes.Keyboard));

        var context = CreateContext(contract);
        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);
        var autoHelp = new FormVoiceCommandAutoHelpTracker(
            context.VoiceSettings,
            Mock.Of<IFormVoiceCommandPromptService>(),
            stateTracker,
            interpreter,
            context.IsoCode);
        var field = await interpreter.GetFocusedFieldAsync();

        var result = await handler.HandleAsync(
            context,
            interpreter,
            field,
            session,
            stateTracker,
            autoHelp,
            CancellationToken.None);

        Assert.True(result.ShouldContinue);
        Assert.NotNull(interpreter.MutableState.FocusedFieldId);
        Assert.Equal(InputMode.Voice, (await interpreter.GetFocusedFieldAsync()).InputMode);
    }

    [Fact]
    public async Task HandleAsync_WhenKeyboardModeActive_BlocksVoiceValueCapture()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");

        telemetry.Setup(t => t.TrackStateEntry(session, It.IsAny<string>()));
        telemetry.Setup(t => t.TrackFieldFocus(session, It.IsAny<string>()));
        telemetry.Setup(t => t.TrackStatusSnapshot(session, It.IsAny<EvaluationFormStatusSnapshot>()));
        telemetry.Setup(t => t.TrackFieldAndGroupStatus(session, It.IsAny<EvaluationDetailedFormStatus>()));
        telemetry.Setup(t => t.TrackFieldAttempt(session, "name", InputModes.Keyboard, false, It.IsAny<int?>()));
        telemetry.Setup(t => t.TrackConstraintViolation(session, "name", "keyboard_mode_active", "warning", TelemetryErrorTriggers.UserInput));
        telemetry.Setup(t => t.TrackRepairAttempt(session, "name", "keyboard_mode_active"));

        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.ForwardConfirmationCaptureToValueCapture();
        speechService
            .Setup(s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, RecognitionProfile, SpeechKeyterms?, CancellationToken>((_, _, _, onStartListening, _, _, _, _) =>
            {
                onStartListening();
                return Task.FromResult<SpeechCaptureResult>(new SpeechCaptureResult("Max", null));
            });
        speechService
            .Setup(s => s.SpeakSafeAsync(
                FormInputFeedbackPromptBuilder.GetVoiceInputForbiddenPrompt("de", null),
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
        var interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: "de",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));
        Assert.True(await interpreter.TrySetFocusedFieldInputModeAsync(InputModes.Keyboard));

        var context = CreateContext(contract);
        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);
        var autoHelp = CreateStrictAutoHelpTracker(context, stateTracker, interpreter);

        var field = (await interpreter.GetFocusedFieldAsync());

        var result = await handler.HandleAsync(
            context,
            interpreter,
            field,
            session,
            stateTracker,
            autoHelp,
            CancellationToken.None);

        Assert.Null(result.DialogResult);
        Assert.False((await interpreter.GetValuesSnapshotAsync()).ContainsKey("name"));
    }

    [Fact]
    public async Task HandleAsync_WhenVoiceInputIsForbiddenByPolicy_PromptsSilentFallback()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");

        telemetry.Setup(t => t.TrackStateEntry(session, It.IsAny<string>()));
        telemetry.Setup(t => t.TrackFieldFocus(session, It.IsAny<string>()));
        telemetry.Setup(t => t.TrackStatusSnapshot(session, It.IsAny<EvaluationFormStatusSnapshot>()));
        telemetry.Setup(t => t.TrackFieldAndGroupStatus(session, It.IsAny<EvaluationDetailedFormStatus>()));
        telemetry.Setup(t => t.TrackFieldAttempt(session, "name", InputModes.Voice, false, It.IsAny<int?>()));
        telemetry.Setup(t => t.TrackConstraintViolation(session, "name", "voice_input_forbidden", "warning", TelemetryErrorTriggers.UserInput));
        telemetry.Setup(t => t.TrackRepairAttempt(session, "name", "voice_input_forbidden"));

        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.ForwardConfirmationCaptureToValueCapture();
        speechService
            .Setup(s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, RecognitionProfile, SpeechKeyterms?, CancellationToken>((_, _, _, onStartListening, _, _, _, _) =>
            {
                onStartListening();
                return Task.FromResult<SpeechCaptureResult>(new SpeechCaptureResult("Max", null));
            });
        speechService
            .Setup(s => s.SpeakSafeAsync(
                FormInputFeedbackPromptBuilder.GetSilentInputOfferPrompt("de", "die Tastatur"),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        speechService
            .Setup(s => s.SpeakSafeAsync(
                FormInputFeedbackPromptBuilder.GetVoiceInputForbiddenPrompt("de", "die Tastatur"),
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

        var contract = CreateMinimalContract(
            privacyClass: PrivacyClass.Secret,
            sensitiveDataPolicy: new SensitiveDataPolicy
            {
                SilentInputFallback = SensitiveDataPolicyDefaults.SilentInputFallbackKeyboard
            });
        var interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: "de",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));

        var context = CreateContext(contract);
        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);
        var autoHelp = CreateStrictAutoHelpTracker(context, stateTracker, interpreter);

        var field = (await interpreter.GetFocusedFieldAsync());

        var result = await handler.HandleAsync(
            context,
            interpreter,
            field,
            session,
            stateTracker,
            autoHelp,
            CancellationToken.None);

        Assert.Null(result.DialogResult);
        Assert.False((await interpreter.GetValuesSnapshotAsync()).ContainsKey("name"));
    }

    [Fact]
    public async Task HandleAsync_WhenReadbackOptInRequired_RequestsConsentAndReadsValue()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        telemetry.Setup(t => t.TrackGlobalCommand(session, "submit"));

        telemetry.Setup(t => t.TrackStateEntry(session, It.IsAny<string>()));
        telemetry.Setup(t => t.TrackFieldFocus(session, It.IsAny<string>()));
        telemetry.Setup(t => t.TrackStatusSnapshot(session, It.IsAny<EvaluationFormStatusSnapshot>()));
        telemetry.Setup(t => t.TrackFieldAndGroupStatus(session, It.IsAny<EvaluationDetailedFormStatus>()));
        telemetry.Setup(t => t.TrackFieldAttempt(session, "name", InputModes.Voice, true, It.IsAny<int?>()));
        telemetry.Setup(t => t.TrackAmbiguityResolved(
            session,
            It.IsAny<string>(),
            It.IsAny<string>(),
            CommandSignalClass.NoCommand,
            It.IsAny<string>(),
            "name",
            It.IsAny<string?>()));

        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.ForwardConfirmationCaptureToValueCapture();
        var transcripts = new Queue<string?>([
            "Geheimwert",
            "übernehmen"
        ]);
        SetupQueuedValueCapture(speechService, transcripts);
        speechService
            .Setup(s => s.SpeakSafeAsync(
                FormInputFeedbackPromptBuilder.GetSilentInputOfferPrompt("de", null),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        speechService
            .Setup(s => s.ConfirmYesNoAsync(
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                FormInputFeedbackPromptBuilder.GetReadbackOptInPrompt("de", "Name", PolitenessLevel.Formal),
                "de",
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var submissionService = CreateBlockedSubmissionService(session);

        var router = CreateSubmitRouter();

        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router.Object);

        var contract = CreateMinimalContract(privacyClass: PrivacyClass.Sensitive);
        var interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: "de",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));

        var context = CreateContext(contract);
        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);
        var autoHelp = CreateStrictAutoHelpTracker(context, stateTracker, interpreter);

        var field = (await interpreter.GetFocusedFieldAsync());

        var result = await handler.HandleAsync(
            context,
            interpreter,
            field,
            session,
            stateTracker,
            autoHelp,
            CancellationToken.None);

        Assert.Equal(EvaluationOutcome.Submitted, result.DialogResult?.Outcome);
        Assert.Equal("Geheimwert", (await interpreter.GetValuesSnapshotAsync())["name"]);
    }

    [Fact]
    public async Task HandleAsync_WhenConfirmationActionIsEdit_RequestsCorrectionAndKeepsFieldFocus()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");

        telemetry.Setup(t => t.TrackStateEntry(session, It.IsAny<string>()));
        telemetry.Setup(t => t.TrackFieldFocus(session, It.IsAny<string>()));
        telemetry.Setup(t => t.TrackStatusSnapshot(session, It.IsAny<EvaluationFormStatusSnapshot>()));
        telemetry.Setup(t => t.TrackFieldAndGroupStatus(session, It.IsAny<EvaluationDetailedFormStatus>()));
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
        var interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: "de",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));
        var context = CreateContext(contract);
        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);
        var autoHelp = CreateStrictAutoHelpTracker(context, stateTracker, interpreter);

        var result = await handler.HandleAsync(
            context,
            interpreter,
            (await interpreter.GetFocusedFieldAsync()),
            session,
            stateTracker,
            autoHelp,
            CancellationToken.None);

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
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        telemetry.Setup(t => t.TrackGlobalCommand(session, "submit"));

        telemetry.Setup(t => t.TrackStateEntry(session, It.IsAny<string>()));
        telemetry.Setup(t => t.TrackFieldFocus(session, It.IsAny<string>()));
        telemetry.Setup(t => t.TrackStatusSnapshot(session, It.IsAny<EvaluationFormStatusSnapshot>()));
        telemetry.Setup(t => t.TrackFieldAndGroupStatus(session, It.IsAny<EvaluationDetailedFormStatus>()));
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
        var interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: "de",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));
        var context = CreateContext(contract);
        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);
        var autoHelp = CreateStrictAutoHelpTracker(context, stateTracker, interpreter);

        var result = await handler.HandleAsync(
            context,
            interpreter,
            (await interpreter.GetFocusedFieldAsync()),
            session,
            stateTracker,
            autoHelp,
            CancellationToken.None);

        Assert.Equal(EvaluationOutcome.Submitted, result.DialogResult?.Outcome);
        Assert.Equal("124", (await interpreter.GetValuesSnapshotAsync())["name"]);
    }

    [Fact]
    public async Task HandleAsync_WhenSensitiveReadbackNotFullyAllowed_UsesMaskedPrompt()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        telemetry.Setup(t => t.TrackGlobalCommand(session, "submit"));

        telemetry.Setup(t => t.TrackStateEntry(session, It.IsAny<string>()));
        telemetry.Setup(t => t.TrackFieldFocus(session, It.IsAny<string>()));
        telemetry.Setup(t => t.TrackStatusSnapshot(session, It.IsAny<EvaluationFormStatusSnapshot>()));
        telemetry.Setup(t => t.TrackFieldAndGroupStatus(session, It.IsAny<EvaluationDetailedFormStatus>()));
        telemetry.Setup(t => t.TrackFieldAttempt(session, "name", InputModes.Voice, true, It.IsAny<int?>()));
        telemetry.Setup(t => t.TrackAmbiguityResolved(
            session,
            It.IsAny<string>(),
            It.IsAny<string>(),
            CommandSignalClass.NoCommand,
            It.IsAny<string>(),
            "name",
            It.IsAny<string?>()));

        var transcripts = new Queue<string?>([
            "Geheimwert",
            "übernehmen"
        ]);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService.ForwardConfirmationCaptureToValueCapture();
        speechService
            .Setup(s => s.CaptureTranscriptAsync(
                It.Is<string>(prompt => prompt.Contains("Endet auf", StringComparison.Ordinal) || prompt.Contains("Name", StringComparison.Ordinal) || prompt.Contains("Alle Felder", StringComparison.Ordinal)),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, RecognitionProfile, SpeechKeyterms?, CancellationToken>((_, _, _, onStartListening, _, _, _, _) =>
            {
                onStartListening();
                return Task.FromResult<SpeechCaptureResult>(new SpeechCaptureResult((transcripts.Count > 0 ? transcripts.Dequeue() : "absenden"), null));
            });
        speechService
            .Setup(s => s.SpeakSafeAsync(It.IsAny<string>(), "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        speechService
            .Setup(s => s.ConfirmYesNoAsync(
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<string>(),
                "de",
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var submissionService = CreateBlockedSubmissionService(session);

        var router = CreateSubmitRouter();
        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router.Object);

        var contract = CreateMinimalContract(privacyClass: PrivacyClass.Sensitive);
        var interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: "de",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));
        var context = CreateContext(contract);
        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);
        var autoHelp = CreateStrictAutoHelpTracker(context, stateTracker, interpreter);

        var result = await handler.HandleAsync(
            context,
            interpreter,
            (await interpreter.GetFocusedFieldAsync()),
            session,
            stateTracker,
            autoHelp,
            CancellationToken.None);

        Assert.Equal(EvaluationOutcome.Submitted, result.DialogResult?.Outcome);
        Assert.Equal("Geheimwert", (await interpreter.GetValuesSnapshotAsync())["name"]);
    }

    private static async Task AssertFieldGroupEntryAsync(string? voiceSummary)
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");

        telemetry
            .Setup(t => t.TrackStateEntry(session, It.IsAny<string>()));
        telemetry
            .Setup(t => t.TrackFieldFocus(session, "name"));
        telemetry
            .Setup(t => t.TrackStatusSnapshot(session, It.IsAny<EvaluationFormStatusSnapshot>()));
        telemetry
            .Setup(t => t.TrackFieldAndGroupStatus(session, It.IsAny<EvaluationDetailedFormStatus>()));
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
        var sequence = new MockSequence();
        speechService.InSequence(sequence)
            .Setup(s => s.SpeakSafeAsync(
                "Feldgruppe main.",
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        if (voiceSummary is not null)
        {
            speechService.InSequence(sequence)
                .Setup(s => s.SpeakSafeAsync(
                    voiceSummary,
                    "de",
                    It.IsAny<VoiceDialogSettings>(),
                    It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
        }
        speechService.InSequence(sequence)
            .Setup(s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, RecognitionProfile, SpeechKeyterms?, CancellationToken>((_, _, _, onStartListening, _, _, _, _) =>
            {
                onStartListening();
                return Task.FromResult<SpeechCaptureResult>(new SpeechCaptureResult("okay weiter", null));
            });

        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var expectedResult = VoiceCommandDialogResult.BackToFormSelection(
            "app",
            "current",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));

        var router = CreateSubmitRouter();
        router
            .Setup(r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.Next),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router.Object);

        var contract = CreateMinimalContract();
        var interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: "de",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));
        var context = CreateContext(contract) with
        {
            FormProjection = CreateFormProjection(("main", voiceSummary))
        };

        var stateTracker = new FormVoiceCommandStateTracker(telemetry.Object, session);
        var autoHelp = CreateStrictAutoHelpTracker(context, stateTracker, interpreter);

        var result = await handler.HandleAsync(
            context,
            interpreter,
            (await interpreter.GetFocusedFieldAsync()),
            session,
            stateTracker,
            autoHelp,
            CancellationToken.None);

        Assert.NotNull(result.DialogResult);
        Assert.Equal(VoiceCommandNavigationKind.BackToFormSelection, result.DialogResult.Navigation);
        speechService.VerifyAll();
    }

    private static void SetupQueuedValueCapture(
        Mock<IFormVoiceCommandSpeechService> speechService,
        Queue<string?> transcripts)
    {
        speechService
            .Setup(s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, RecognitionProfile, SpeechKeyterms?, CancellationToken>((_, _, _, onStartListening, _, _, _, _) =>
            {
                onStartListening();
                var transcript = transcripts.Count > 0 ? transcripts.Dequeue() : "absenden";
                return Task.FromResult(new SpeechCaptureResult(transcript, null));
            });
    }

    private static Mock<IFormVoiceCommandSubmissionService> CreateBlockedSubmissionService(EvaluationSession session)
    {
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        submissionService
            .Setup(s => s.TrySubmitAsync(
                It.IsAny<IFormDialogRuntime>(),
                It.IsAny<FormContract>(),
                session,
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<IFormVoiceCommandDialogStateTracker>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(FormSubmissionResult.BlockedAwaitingCorrection);
        return submissionService;
    }

    private static Mock<IFormVoiceCommandGlobalCommandRouter> CreateSubmitRouter()
    {
        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        router
            .Setup(r => r.TryHandleAsync(
                It.Is<CommandId>(c => c.Value == "submit"),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(VoiceCommandDialogResult.Submitted(
                "app",
                "current",
                ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase)));
        return router;
    }

    private static FormVoiceCommandAutoHelpTracker CreateStrictAutoHelpTracker(
        FormVoiceCommandContext context,
        FormVoiceCommandStateTracker stateTracker,
        FormInterpreterRuntimeOwner interpreter)
    {
        var promptService = new Mock<IFormVoiceCommandPromptService>(MockBehavior.Strict);
        return new FormVoiceCommandAutoHelpTracker(
            context.VoiceSettings,
            promptService.Object,
            stateTracker,
            interpreter,
            context.IsoCode);
    }

    private static FormVoiceCommandContext CreateGermanCommandContext(FormContract contract)
    {
        var application = new ApplicationDescriptor
        {
            ApplicationId = "app",
            DisplayName = new LocalizedText { ["de"] = "App" },
            Description = new LocalizedText { ["de"] = "App" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            Forms =
            [
                new FormDescriptor
                {
                    FormId = FormId.From("current"),
                    DisplayName = new LocalizedText { ["de"] = "Teil 1" },
                    Description = new LocalizedText { ["de"] = "Teil 1" },
                    LatestContractVersion = "1",
                    AvailableContractVersions = ["1"]
                }
            ]
        };

        return new FormVoiceCommandContext(
            SessionIdentity: new FormVoiceCommandSessionIdentity(
                IsoCode: "de",
                ApplicationId: "app",
                FormId: "current",
                WakeWordActivationForms: ["okay"]),
            Selection: new FormVoiceCommandSelectionContext(
                VoiceSettings: new VoiceDialogSettings(),
                Application: application,
                CompletedFormIds: ImmutableHashSet.Create<string>(StringComparer.OrdinalIgnoreCase),
                Form: application.Forms[0],
                Contract: contract),
            Values: new FormVoiceCommandValueSnapshot(
                ValuesByVariableId: ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
                SharedAdoptions: []));
    }

    private static FormSurfaceDefinition CreateFormProjection(params (string FieldGroupId, string? VoiceSummary)[] fieldGroups)
    {
        var fieldGroupsById = fieldGroups.ToDictionary(
            fieldGroup => fieldGroup.FieldGroupId,
            fieldGroup => new FormSurfaceFieldGroupInfo(
                fieldGroup.FieldGroupId,
                title: fieldGroup.FieldGroupId,
                voiceSummary: fieldGroup.VoiceSummary),
            StringComparer.OrdinalIgnoreCase);

        return new FormSurfaceDefinition("main", fieldGroupsById, []);
    }
}
