using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.AdditionalFieldProposalTestContract;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.AdditionalFieldProposalTestTurn;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandAdditionalFieldProposalFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft die Verarbeitung mehrerer Vorschläge über aufeinanderfolgende Formularrevisionen.
/// </summary>
[Collection(nameof(FormVoiceCommandAdditionalFieldProposalHandlerTests))]
public sealed class FormVoiceCommandAdditionalFieldProposalSequenceTests
{
    [Fact]
    public async Task ProposeAsync_WhenTwoCandidatesAreAcceptedInSequence_AppliesBothAndKeepsFocus()
    {
        var contract = CreateContract();
        IFormDialogRuntime interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);
        var commandTelemetry = new Mock<IEvaluationCommandTelemetry>(MockBehavior.Loose);
        var (handler, _, spokenTexts) = CreateHandler(commandTelemetry.Object, "ja");
        var (turnContext, _) = CreateTurnContext(interpreter, contract);

        await handler.ProposeAsync(turnContext, "Stadt: Berlin", CancellationToken.None);
        await handler.ProposeAsync(turnContext, "Notiz: Park", CancellationToken.None);

        var values = await interpreter.GetValuesSnapshotAsync();
        Assert.Equal("Berlin", values["city"]);
        Assert.Equal("Park", values["note"]);
        Assert.Equal("nameField", (await interpreter.GetFocusedFieldAsync()).FieldId);
        Assert.Contains(
            FormAdditionalFieldProposalPromptBuilder.GetAppliedPrompt(
                contract, "de", "Stadt", "Berlin", PolitenessLevel.Formal),
            spokenTexts);
        Assert.Contains(
            FormAdditionalFieldProposalPromptBuilder.GetAppliedPrompt(
                contract, "de", "Notiz", "Park", PolitenessLevel.Formal),
            spokenTexts);
    }

    [Fact]
    public async Task ProposeAsync_WhenTwoCandidatesArriveInOneUtterance_FirstAcceptedSecondDeclined_AppliesOnlyTheFirst()
    {
        var contract = CreateContract();
        IFormDialogRuntime interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);
        var commandTelemetry = new Mock<IEvaluationCommandTelemetry>(MockBehavior.Loose);
        var (handler, _, spokenTexts) = CreateHandler(commandTelemetry.Object, ["ja", "nein"]);
        var (turnContext, session) = CreateTurnContext(interpreter, contract);

        await handler.ProposeAsync(turnContext, "Stadt: Berlin; Notiz: Park", CancellationToken.None);

        var values = await interpreter.GetValuesSnapshotAsync();
        Assert.Equal("Berlin", values["city"]);
        Assert.False(values.ContainsKey("note"));
        Assert.Equal("nameField", (await interpreter.GetFocusedFieldAsync()).FieldId);
        Assert.Contains(
            FormAdditionalFieldProposalPromptBuilder.GetAppliedPrompt(
                contract, "de", "Stadt", "Berlin", PolitenessLevel.Formal),
            spokenTexts);
        Assert.DoesNotContain(
            FormAdditionalFieldProposalPromptBuilder.GetAppliedPrompt(
                contract, "de", "Notiz", "Park", PolitenessLevel.Formal),
            spokenTexts);
        commandTelemetry.Verify(
            t => t.TrackAmbiguityResolved(
                session,
                TelemetryAmbiguityTypes.FieldNameVsContent,
                TelemetryAmbiguityResolutionStrategies.OptInProposal,
                TelemetryAmbiguitySignalClasses.Clear,
                TelemetryAmbiguityResults.Accepted,
                "cityField",
                null),
            Times.Once);
        commandTelemetry.Verify(
            t => t.TrackAmbiguityResolved(
                session,
                TelemetryAmbiguityTypes.FieldNameVsContent,
                TelemetryAmbiguityResolutionStrategies.OptInProposal,
                TelemetryAmbiguitySignalClasses.Clear,
                TelemetryAmbiguityResults.Corrected,
                "noteField",
                null),
            Times.Once);
    }

    [Fact]
    public async Task ProposeAsync_WhenTwoCandidatesArriveInOneUtterance_BothAccepted_AppliesBothAgainstSuccessiveRevisions()
    {
        var contract = CreateContract();
        var interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);
        IFormDialogRuntime runtime = interpreter;
        var commandTelemetry = new Mock<IEvaluationCommandTelemetry>(MockBehavior.Loose);
        var (handler, _, spokenTexts) = CreateHandler(commandTelemetry.Object, "ja");
        var (turnContext, session) = CreateTurnContext(interpreter, contract);
        var revisionBefore = interpreter.MutableState.StateRevision;

        await handler.ProposeAsync(turnContext, "Stadt: Berlin; Notiz: Park", CancellationToken.None);

        var values = await runtime.GetValuesSnapshotAsync();
        Assert.Equal("Berlin", values["city"]);
        Assert.Equal("Park", values["note"]);
        Assert.Equal(revisionBefore + 2, interpreter.MutableState.StateRevision);
        Assert.Equal("nameField", (await runtime.GetFocusedFieldAsync()).FieldId);
        Assert.Contains(
            FormAdditionalFieldProposalPromptBuilder.GetAppliedPrompt(
                contract, "de", "Stadt", "Berlin", PolitenessLevel.Formal),
            spokenTexts);
        Assert.Contains(
            FormAdditionalFieldProposalPromptBuilder.GetAppliedPrompt(
                contract, "de", "Notiz", "Park", PolitenessLevel.Formal),
            spokenTexts);
        commandTelemetry.Verify(
            t => t.TrackAmbiguityResolved(
                session,
                TelemetryAmbiguityTypes.FieldNameVsContent,
                TelemetryAmbiguityResolutionStrategies.OptInProposal,
                TelemetryAmbiguitySignalClasses.Clear,
                TelemetryAmbiguityResults.Accepted,
                "cityField",
                null),
            Times.Once);
        commandTelemetry.Verify(
            t => t.TrackAmbiguityResolved(
                session,
                TelemetryAmbiguityTypes.FieldNameVsContent,
                TelemetryAmbiguityResolutionStrategies.OptInProposal,
                TelemetryAmbiguitySignalClasses.Clear,
                TelemetryAmbiguityResults.Accepted,
                "noteField",
                null),
            Times.Once);
    }
}
