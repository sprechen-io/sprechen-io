using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.AdditionalFieldProposalTestContract;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.AdditionalFieldProposalTestTurn;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandAdditionalFieldProposalFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft Validierung und Regelrückmeldungen beim Übernehmen oder Verwerfen eines Vorschlags.
/// </summary>
[Collection(nameof(FormVoiceCommandAdditionalFieldProposalHandlerTests))]
public sealed class FormVoiceCommandAdditionalFieldProposalTransactionTests
{
    [Fact]
    public async Task ProposeAsync_WhenValidationRejectsAcceptedValue_LeavesFormUnchangedAndRecordsCorrected()
    {
        var contract = CreateContract(constrainCity: true);
        IFormDialogRuntime interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);
        var commandTelemetry = new Mock<IEvaluationCommandTelemetry>(MockBehavior.Loose);
        var (handler, _, spokenTexts) = CreateHandler(commandTelemetry.Object, "ja");
        var (turnContext, session) = CreateTurnContext(interpreter, contract);

        await handler.ProposeAsync(turnContext, "Stadt: Berlin", CancellationToken.None);

        var values = await interpreter.GetValuesSnapshotAsync();
        Assert.False(values.ContainsKey("city"));
        VerifyOutcome(commandTelemetry, session, TelemetryAmbiguityResults.Corrected);

        // Die Rückmeldung soll den modellierten Grund der verletzten Bedingung
        // enthalten und nicht nur den allgemeinen Fehlertext.
        var blockedText = Assert.Single(
            spokenTexts,
            text => text.Contains("Diese Stadt ist nicht zulässig.", StringComparison.Ordinal));
        Assert.DoesNotContain(
            FormAdditionalFieldProposalPromptBuilder.GetInvalidPrompt(
                contract, "de", "Stadt", "Berlin", PolitenessLevel.Formal),
            spokenTexts);

        // Da für dieses zusätzliche Feld keine weitere Aufnahme folgt, darf der
        // Text keinen neuen Wert anfordern. Er soll die unterbliebene Übernahme benennen.
        Assert.DoesNotContain("Bitte nennen Sie einen neuen Wert.", blockedText, StringComparison.Ordinal);
        Assert.EndsWith(
            FormAdditionalFieldProposalPromptBuilder.GetUnchangedAssurance(contract, "de", PolitenessLevel.Formal),
            blockedText,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProposeAsync_WhenARuleLoopBreaksInADiscardedTransaction_DoesNotSignalTheBreach()
    {
        var contract = CreateContract(constrainCity: true, addNonConvergingRule: true);
        var loopGuardFeedback = new Mock<IFormRuleLoopGuardFeedback>(MockBehavior.Loose);
        var interpreter = CreateInterpreter(contract, loopGuardFeedback.Object);
        var commandTelemetry = new Mock<IEvaluationCommandTelemetry>(MockBehavior.Loose);
        var (handler, _, _) = CreateHandler(commandTelemetry.Object, "ja");
        var (turnContext, session) = CreateTurnContext(interpreter, contract);

        await handler.ProposeAsync(turnContext, "Stadt: Berlin", CancellationToken.None);

        // Die verworfene Transaktion darf ihren vorläufigen Regelzustand nicht
        // als Fehler des übernommenen Formularzustands melden.
        loopGuardFeedback.Verify(feedback => feedback.OnRuleLoopGuardBreach(), Times.Never);
        Assert.False((await interpreter.GetValuesSnapshotAsync()).ContainsKey("city"));
        VerifyOutcome(commandTelemetry, session, TelemetryAmbiguityResults.Corrected);
    }

    [Fact]
    public async Task ProposeAsync_WhenARuleLoopBreaksInAPublishedTransaction_SignalsTheBreachOnce()
    {
        var contract = CreateContract(addNonConvergingRule: true);
        var loopGuardFeedback = new Mock<IFormRuleLoopGuardFeedback>(MockBehavior.Loose);
        var interpreter = CreateInterpreter(contract, loopGuardFeedback.Object);
        var commandTelemetry = new Mock<IEvaluationCommandTelemetry>(MockBehavior.Loose);
        var (handler, _, _) = CreateHandler(commandTelemetry.Object, "ja");
        var (turnContext, session) = CreateTurnContext(interpreter, contract);

        await handler.ProposeAsync(turnContext, "Stadt: Berlin", CancellationToken.None);

        Assert.Equal("Berlin", (await interpreter.GetValuesSnapshotAsync())["city"]);
        loopGuardFeedback.Verify(feedback => feedback.OnRuleLoopGuardBreach(), Times.Once);
        VerifyOutcome(commandTelemetry, session, TelemetryAmbiguityResults.Accepted);
    }

    private static IFormDialogRuntime CreateInterpreter(
        FormContract contract,
        IFormRuleLoopGuardFeedback loopGuardFeedback)
    {
        var parser = new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver());
        return new FormDialogRuntimeFactory(parser).Create(
            contract,
            "de",
            ImmutableDictionary<string, string>.Empty,
            PolitenessLevel.Formal,
            sessionId: null,
            loopGuardFeedback);
    }
}
