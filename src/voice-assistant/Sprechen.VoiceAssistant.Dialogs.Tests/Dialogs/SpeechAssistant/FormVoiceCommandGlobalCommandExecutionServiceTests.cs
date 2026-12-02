using Moq;
using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandStateTrackerTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandGlobalCommandExecutionServiceTests
{
    private readonly Mock<IEvaluationTelemetry> _telemetry = new(MockBehavior.Strict);
    private readonly Mock<IFormVoiceCommandGlobalCommandRouter> _router = new(MockBehavior.Strict);
    private readonly Mock<IFormDialogRuntime> _interpreter = new(MockBehavior.Strict);

    [Fact]
    public async Task ExecuteAsync_WhenRouterReturnsDialogResult_TracksCommandAndReturnsDialogResult()
    {
        var session = new EvaluationSession("session-1", EvaluationChannel.Voice, "app", "app/form");
        var stateTracker = new FormVoiceCommandStateTracker(_telemetry.Object, session);
        var expectedResult = VoiceCommandNavigationResults.BackToFormSelection(
            "app",
            "form",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));

        _telemetry
            .Setup(t => t.TrackGlobalCommand(session, GlobalCommandIds.Next));
        _router
            .Setup(r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.Next),
                It.Is<FormVoiceCommandGlobalCommandContext>(commandContext =>
                    commandContext.CommandId == GlobalCommandIds.Next
                    && commandContext.Argument == "arg"
                    && commandContext.Session == session
                    && commandContext.Interpreter == _interpreter.Object),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        var result = await ExecuteAsync(session, stateTracker, $" {GlobalCommandIds.Next} ", argument: "arg");

        Assert.Same(expectedResult, result.DialogResult);
        _telemetry.VerifyAll();
        _router.VerifyAll();
    }

    [Fact]
    public async Task ExecuteAsync_WhenRouterReturnsNull_ReturnsContinueResult()
    {
        var session = new EvaluationSession("session-2", EvaluationChannel.Voice, "app", "app/form");
        var stateTracker = new FormVoiceCommandStateTracker(_telemetry.Object, session);

        ExpectStateEntries(
            _telemetry, session, DialogStates.Prompting, DialogStates.Listening, DialogStates.Interpreting);
        _telemetry
            .Setup(t => t.TrackGlobalCommand(session, GlobalCommandIds.Help));
        _telemetry
            .Setup(t => t.TrackStateEntry(session, DialogStates.Prompting));
        _router
            .Setup(r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.Help),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((VoiceCommandDialogResult?)null);

        AdvanceToInterpretation(stateTracker, "main");

        var result = await ExecuteAsync(session, stateTracker, GlobalCommandIds.Help, argument: null);

        Assert.Null(result.DialogResult);
        Assert.False(result.WasSubmitted);
        _telemetry.VerifyAll();
        _router.VerifyAll();
    }

    // Spalten: hasExplicitCommandPrefix, isLiteralMode, trimmedTranscript, parsedCommandId, expected.
    [Theory]
    // Ein explizites Befehlspräfix oder die konfigurierte Aktivierungsform erlaubt hier die Befehlsausführung.
    [InlineData(true, false, "foo", GlobalCommandIds.Help, true)]
    [InlineData(false, false, "okay guide help", GlobalCommandIds.Help, true)]
    [InlineData(false, false, "okay guide weiter", GlobalCommandIds.Next, true)]
    [InlineData(false, false, "okay guide abbrechen", GlobalCommandIds.Cancel, true)]
    [InlineData(false, false, "okay guide hilfe", GlobalCommandIds.Help, true)]
    [InlineData(false, false, "okay guide change language", GlobalCommandIds.ChangeLanguage, true)]
    [InlineData(false, false, "okay guide change politeness", GlobalCommandIds.ChangePoliteness, true)]
    // „okay“ allein entspricht keiner der in diesem Test konfigurierten Aktivierungsformen.
    [InlineData(false, false, "okay weiter", GlobalCommandIds.Next, false)]
    // Diese Befehlswörter bleiben ohne Aktivierungsform in diesem Kontext als Eingabe erhalten.
    [InlineData(false, false, "normaler freitext", GlobalCommandIds.Help, false)]
    [InlineData(false, false, "hilfe", GlobalCommandIds.Help, false)]
    [InlineData(false, false, "abbrechen", GlobalCommandIds.Cancel, false)]
    [InlineData(false, false, "normaler freitext", GlobalCommandIds.OpenApplications, false)]
    [InlineData(false, false, "normaler freitext", GlobalCommandIds.ChangeLanguage, false)]
    [InlineData(false, false, "wiederholen", GlobalCommandIds.Repeat, false)]
    [InlineData(false, false, "bitte wiederholen", GlobalCommandIds.Repeat, false)]
    [InlineData(false, false, "meine adresse ist wiederholen strasse 1", GlobalCommandIds.Repeat, false)]
    [InlineData(false, false, "weiter", GlobalCommandIds.Next, false)]
    [InlineData(false, false, "absenden", GlobalCommandIds.Submit, false)]
    [InlineData(false, false, "ich gehe weiter nach hause", GlobalCommandIds.Next, false)]
    [InlineData(false, false, "übernehmen", GlobalCommandIds.AcceptValue, false)]
    [InlineData(false, false, "ändern", GlobalCommandIds.EditValue, false)]
    // Außerhalb des wörtlichen Modus erlauben alleinstehende Modusbefehle den Wechsel auch ohne Aktivierungsform.
    // Ein in einen Satz eingebettetes „buchstabieren“ reicht dafür nicht aus.
    [InlineData(false, false, "buchstabieren an", GlobalCommandIds.InputModeSpelling, true)]
    [InlineData(false, false, "buchstabieren", GlobalCommandIds.InputModeSpelling, true)]
    [InlineData(false, false, "ziffernmodus", GlobalCommandIds.InputModeDigits, true)]
    [InlineData(false, false, "spracheingabe", GlobalCommandIds.InputModeVoice, true)]
    [InlineData(false, false, "tastatureingabe", GlobalCommandIds.InputModeKeyboard, true)]
    [InlineData(false, false, "wörtlich", GlobalCommandIds.InputModeLiteral, true)]
    [InlineData(false, false, "ich moechte das jetzt buchstabieren bitte", GlobalCommandIds.InputModeSpelling, false)]
    // Im wörtlichen Modus bleiben gewöhnliche Befehlswörter ohne Aktivierungsform Eingabe.
    // Der alleinstehende Befehl zum Beenden dieses Modus bleibt als Ausnahme ausführbar.
    [InlineData(false, true, "weiter", GlobalCommandIds.Next, false)]
    [InlineData(false, true, "okay guide weiter", GlobalCommandIds.Next, true)]
    [InlineData(false, true, "abbrechen", GlobalCommandIds.Cancel, false)]
    [InlineData(false, true, "okay guide abbrechen", GlobalCommandIds.Cancel, true)]
    [InlineData(false, true, "buchstabieren", GlobalCommandIds.InputModeSpelling, false)]
    [InlineData(false, true, "literal aus", GlobalCommandIds.InputModeLiteralOff, true)]
    [InlineData(false, true, "okay guide literal aus", GlobalCommandIds.InputModeLiteralOff, true)]
    [InlineData(false, true, "ich sage literal aus zum spass", GlobalCommandIds.InputModeLiteralOff, false)]
    public void ShouldExecuteParsedCommand_FollowsExpectedRules(
        bool hasExplicitCommandPrefix,
        bool isLiteralMode,
        string trimmedTranscript,
        string parsedCommandId,
        bool expected)
    {
        var context = CreateContext();
        context = context with
        {
            SessionIdentity = context.SessionIdentity with { WakeWordActivationForms = ["okay guide", "ok guide"] }
        };

        var result = FormVoiceCommandCommandSemantics.ShouldExecuteParsedCommand(
            context,
            hasExplicitCommandPrefix,
            isLiteralMode,
            trimmedTranscript,
            parsedCommandId);

        Assert.Equal(expected, result);
    }

    private Task<FormVoiceCommandFieldHandlingResult> ExecuteAsync(
        EvaluationSession session,
        FormVoiceCommandStateTracker stateTracker,
        string commandId,
        string? argument)
        => new FormVoiceCommandGlobalCommandExecutionService(_telemetry.Object, _router.Object).ExecuteAsync(
            CreateContext(),
            _interpreter.Object,
            session,
            stateTracker,
            commandId,
            argument,
            CancellationToken.None);

    private static FormVoiceCommandContext CreateContext()
    {
        var form = FormVoiceCommandContextFixture.CreateGermanForm("form", "Form");
        var application = FormVoiceCommandContextFixture.CreateGermanApplication("app", "App", form);

        var contract = GermanMainFormTestContract.Create(
            applicationId: "app",
            formId: FormId.From("form"),
            variables: [],
            fields: [],
            fieldGroups: []);

        return FormVoiceCommandContextFixture.CreateEmptyContext(
            new FormVoiceCommandSessionIdentity("de", "app", "form", []),
            new VoiceDialogSettings(),
            application,
            form,
            contract);
    }
}
