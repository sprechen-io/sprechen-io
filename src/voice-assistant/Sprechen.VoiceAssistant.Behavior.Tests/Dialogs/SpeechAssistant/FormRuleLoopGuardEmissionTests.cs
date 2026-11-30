using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.VoiceAssistant.InputParsing.Dialogs.SpeechAssistant;
using Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft die Reaktion auf nicht konvergierende Initialisierungsregeln.
/// Die Laufzeit meldet den Fehler an die Sprachausgabe-Schnittstelle und die Navigationstelemetrie und stellt den vorherigen Feldwert wieder her.
/// Konvergierende Regeln dürfen diese Fehlermeldungen nicht auslösen.
/// </summary>
public sealed class FormRuleLoopGuardEmissionTests
{
    [Fact]
    public async Task LoopGuardBreach_OnNonConvergingOnInitRules_SurfacesErrorCodeAudiblyAndEmitsNavigationErrorTelemetry()
    {
        var session = new EvaluationSession("session-1", EvaluationChannel.Voice, "app", "app/current");
        var formTelemetry = new Mock<IEvaluationFormStatusTelemetry>();
        var captureFeedback = new Mock<ISpeechCaptureFeedback>();
        var loopGuardFeedback = new FormRuleLoopGuardFeedback(formTelemetry.Object, captureFeedback.Object, session);

        // Die Initialisierungsregeln wechseln den Wert ohne Konvergenz bereits beim Aufbau der Laufzeit.
        var runtime = CreateRuntimeOwner(
            FormRuleLoopGuardTestContracts.CreateNonConvergingRulesContract(),
            loopGuardFeedback,
            session.SessionId,
            ImmutableDictionary<string, string>.Empty.Add("flag", "false"));

        // Den modellierten Fehlercode an die Schnittstelle für Erfassungsfehler melden.
        captureFeedback.Verify(
            feedback => feedback.ReportFailureAsync(
                SpeechErrorCode.FormRuleLoopGuardExceeded,
                RuntimeErrorCodes.RuleLoopMaxIterationsExceeded),
            Times.Once);

        // Die Navigationstelemetrie erhält Fehlerklasse und Geltungsbereich ohne Feldwerte.
        formTelemetry.Verify(
            telemetry => telemetry.TrackNavigationError(session, NavigationErrorCodes.LostContext, ConstraintScopes.CrossGroup),
            Times.Once);

        // Der Feldwert muss auf dem Stand vor der Regelausführung bleiben.
        var values = await runtime.GetValuesSnapshotAsync();
        Assert.Equal("false", values["flag"]);
    }

    [Fact]
    public void LoopGuardBreach_SignalsThroughTheProductionRuntimeFactory()
    {
        // Auch die produktive Laufzeitfabrik muss den übergebenen Empfänger für Regelabbrüche anbinden.
        var loopGuardFeedback = new Mock<IFormRuleLoopGuardFeedback>();
        var context = new Mock<IFormDialogRuntimeContext>();
        context.SetupGet(item => item.IsoCode).Returns("de");
        context.SetupGet(item => item.Contract).Returns(FormRuleLoopGuardTestContracts.CreateNonConvergingRulesContract());
        context.SetupGet(item => item.VoiceSettings).Returns(new VoiceDialogSettings());
        context.SetupGet(item => item.ValuesByVariableId).Returns(ImmutableDictionary<string, string>.Empty);

        var factory = new FormDialogRuntimeFactory(CreateTranscriptParser());

        _ = factory.Create(context.Object, "session-1", loopGuardFeedback.Object);

        loopGuardFeedback.Verify(feedback => feedback.OnRuleLoopGuardBreach(), Times.Once);
    }

    [Fact]
    public void ConvergingOnInitRules_EmitNoLoopGuardSignals()
    {
        var session = new EvaluationSession("session-1", EvaluationChannel.Voice, "app", "app/current");
        var formTelemetry = new Mock<IEvaluationFormStatusTelemetry>();
        var captureFeedback = new Mock<ISpeechCaptureFeedback>();
        var loopGuardFeedback = new FormRuleLoopGuardFeedback(formTelemetry.Object, captureFeedback.Object, session);

        _ = CreateRuntimeOwner(FormRuleLoopGuardTestContracts.CreateConvergingRulesContract(), loopGuardFeedback, session.SessionId);

        // Konvergierende Regeln dürfen weder den Fehlerempfänger noch die Navigationstelemetrie aufrufen.
        captureFeedback.Verify(
            feedback => feedback.ReportFailureAsync(It.IsAny<SpeechErrorCode>(), It.IsAny<string>()),
            Times.Never);
        formTelemetry.Verify(
            telemetry => telemetry.TrackNavigationError(It.IsAny<EvaluationSession>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    private static IFormDialogTrustedValueState CreateRuntimeOwner(
        FormContract contract,
        IFormRuleLoopGuardFeedback loopGuardFeedback,
        string sessionId,
        ImmutableDictionary<string, string>? initialValues = null)
        => new FormDialogRuntimeFactory(CreateTranscriptParser()).Create(
            contract,
            "de",
            initialValues ?? ImmutableDictionary<string, string>.Empty,
            PolitenessLevel.Formal,
            sessionId,
            loopGuardFeedback);

    private static IFormTranscriptParser CreateTranscriptParser()
        => FormTranscriptParsers.CreateDefault(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver());
}
