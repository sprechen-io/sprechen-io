using Moq;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionCommandFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionHandlerFactory;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionTestTelemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionSpeechFixture;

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
        var session = CreateTestSession();

        SetupFieldEntryTelemetry(telemetry, session, "nameField");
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
        SetupOrderedEntrySpeech(
            speechService,
            "Feldgruppe Schritt 1: Vorname.",
            promptMatches: prompt => prompt.EndsWith("Zur Information. Vorname. Der vorgegebene Wert lautet: Marta. ist Marta", StringComparison.Ordinal));

        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var router = CreateBackToSelectionRouter(GlobalCommandIds.Next);

        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router.Object);

        var context = CreateGuidedNamePairContext();
        var turn = new FormVoiceCommandFieldInteractionTurn(context, telemetry.Object, session);
        var interpreter = turn.Interpreter;
        var field = await interpreter.GetFocusedFieldAsync();

        // Schon vor dem Aufruf liegt der Fokus auf dem bearbeitbaren Namensfeld.
        Assert.Equal("nameField", field.FieldId);

        var result = await turn.RunAsync(handler, field);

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
        var interpreter = DeniedGuidedEntryFixture.CreateInterpreter(keyboardMode, canMoveNext);
        if (keyboardMode)
            Assert.True(await interpreter.TrySetFocusedFieldInputModeAsync(InputModes.Keyboard));
        var entry = new DeniedGuidedEntryFixture(interpreter);
        var output = entry.Output;

        await entry.RunAsync();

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

        await entry.RunAsync();

        Assert.DoesNotContain(output, item => item.Text == guidance);
        entry.VerifyNoValueCapture();
    }

    private static async Task AssertFieldGroupEntryAsync(string? voiceSummary)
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
        SetupOrderedEntrySpeech(speechService, "Feldgruppe main.", voiceSummary);

        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var router = CreateBackToSelectionRouter(GlobalCommandIds.Next);

        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router.Object);

        var context = CreateGroupEntryContext(voiceSummary);
        var turn = new FormVoiceCommandFieldInteractionTurn(context, telemetry.Object, session);

        var result = await turn.RunAsync(handler);

        Assert.NotNull(result.DialogResult);
        Assert.Equal(VoiceCommandNavigationKind.BackToFormSelection, result.DialogResult.Navigation);
        speechService.VerifyAll();
    }
}
