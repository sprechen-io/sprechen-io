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
        var fixture = new LoopGuardEmissionFixture();

        // Die Initialisierungsregeln wechseln den Wert ohne Konvergenz bereits beim Aufbau der Laufzeit.
        var runtime = fixture.CreateRuntimeOwner(
            FormRuleLoopGuardTestContracts.CreateNonConvergingRulesContract(),
            ImmutableDictionary<string, string>.Empty.Add("flag", "false"));

        // Den modellierten Fehlercode an die Schnittstelle für Erfassungsfehler melden.
        fixture.CaptureFeedback.Verify(
            feedback => feedback.ReportFailureAsync(
                SpeechErrorCode.FormRuleLoopGuardExceeded,
                RuntimeErrorCodes.RuleLoopMaxIterationsExceeded),
            Times.Once);

        // Die Navigationstelemetrie erhält Fehlerklasse und Geltungsbereich ohne Feldwerte.
        fixture.FormTelemetry.Verify(
            telemetry => telemetry.TrackNavigationError(fixture.Session, NavigationErrorCodes.LostContext, ConstraintScopes.CrossGroup),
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

        var factory = CreateRuntimeFactory();

        _ = factory.Create(context.Object, "session-1", loopGuardFeedback.Object);

        loopGuardFeedback.Verify(feedback => feedback.OnRuleLoopGuardBreach(), Times.Once);
    }

    [Fact]
    public void ConvergingOnInitRules_EmitNoLoopGuardSignals()
    {
        var fixture = new LoopGuardEmissionFixture();

        _ = fixture.CreateRuntimeOwner(FormRuleLoopGuardTestContracts.CreateConvergingRulesContract());

        // Konvergierende Regeln dürfen weder den Fehlerempfänger noch die Navigationstelemetrie aufrufen.
        fixture.CaptureFeedback.Verify(
            feedback => feedback.ReportFailureAsync(It.IsAny<SpeechErrorCode>(), It.IsAny<string>()),
            Times.Never);
        fixture.FormTelemetry.Verify(
            telemetry => telemetry.TrackNavigationError(It.IsAny<EvaluationSession>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    private static FormDialogRuntimeFactory CreateRuntimeFactory()
        => new(FormTranscriptParsers.CreateDefault(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver()));

    private sealed class LoopGuardEmissionFixture
    {
        internal EvaluationSession Session { get; } = new("session-1", EvaluationChannel.Voice, "app", "app/current");
        internal Mock<IEvaluationFormStatusTelemetry> FormTelemetry { get; } = new();
        internal Mock<ISpeechCaptureFeedback> CaptureFeedback { get; } = new();

        internal IFormDialogTrustedValueState CreateRuntimeOwner(
            FormContract contract,
            ImmutableDictionary<string, string>? initialValues = null)
        {
            var loopGuardFeedback = new FormRuleLoopGuardFeedback(FormTelemetry.Object, CaptureFeedback.Object, Session);
            return CreateRuntimeFactory().Create(
                contract,
                "de",
                initialValues ?? ImmutableDictionary<string, string>.Empty,
                PolitenessLevel.Formal,
                Session.SessionId,
                loopGuardFeedback);
        }
    }
}
