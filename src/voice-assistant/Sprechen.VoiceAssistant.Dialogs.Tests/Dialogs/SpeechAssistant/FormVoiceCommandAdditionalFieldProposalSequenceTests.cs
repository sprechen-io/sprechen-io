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
        var (interpreter, _, handler, _, spokenTexts) = CreateScenario(contract, ["ja"]);
        IFormDialogRuntime runtime = interpreter;
        var (turnContext, _) = CreateTurnContext(interpreter, contract);

        await handler.ProposeAsync(turnContext, "Stadt: Berlin", CancellationToken.None);
        await handler.ProposeAsync(turnContext, "Notiz: Park", CancellationToken.None);

        var values = await runtime.GetValuesSnapshotAsync();
        Assert.Equal("Berlin", values["city"]);
        Assert.Equal("Park", values["note"]);
        Assert.Equal("nameField", (await runtime.GetFocusedFieldAsync()).FieldId);
        Assert.Contains(AppliedPrompt(contract, "Stadt", "Berlin"), spokenTexts);
        Assert.Contains(AppliedPrompt(contract, "Notiz", "Park"), spokenTexts);
    }

    [Fact]
    public async Task ProposeAsync_WhenTwoCandidatesArriveInOneUtterance_FirstAcceptedSecondDeclined_AppliesOnlyTheFirst()
    {
        var contract = CreateContract();
        var (interpreter, commandTelemetry, handler, _, spokenTexts) = CreateScenario(contract, ["ja", "nein"]);
        IFormDialogRuntime runtime = interpreter;
        var (turnContext, session) = CreateTurnContext(interpreter, contract);

        await handler.ProposeAsync(turnContext, "Stadt: Berlin; Notiz: Park", CancellationToken.None);

        var values = await runtime.GetValuesSnapshotAsync();
        Assert.Equal("Berlin", values["city"]);
        Assert.False(values.ContainsKey("note"));
        Assert.Equal("nameField", (await runtime.GetFocusedFieldAsync()).FieldId);
        Assert.Contains(AppliedPrompt(contract, "Stadt", "Berlin"), spokenTexts);
        Assert.DoesNotContain(AppliedPrompt(contract, "Notiz", "Park"), spokenTexts);
        VerifyOutcome(commandTelemetry, session, TelemetryAmbiguityResults.Accepted, "cityField");
        VerifyOutcome(commandTelemetry, session, TelemetryAmbiguityResults.Corrected, "noteField");
    }

    [Fact]
    public async Task ProposeAsync_WhenTwoCandidatesArriveInOneUtterance_BothAccepted_AppliesBothAgainstSuccessiveRevisions()
    {
        var contract = CreateContract();
        var (interpreter, commandTelemetry, handler, _, spokenTexts) = CreateScenario(contract, ["ja"]);
        IFormDialogRuntime runtime = interpreter;
        var (turnContext, session) = CreateTurnContext(interpreter, contract);
        var revisionBefore = interpreter.MutableState.StateRevision;

        await handler.ProposeAsync(turnContext, "Stadt: Berlin; Notiz: Park", CancellationToken.None);

        var values = await runtime.GetValuesSnapshotAsync();
        Assert.Equal("Berlin", values["city"]);
        Assert.Equal("Park", values["note"]);
        Assert.Equal(revisionBefore + 2, interpreter.MutableState.StateRevision);
        Assert.Equal("nameField", (await runtime.GetFocusedFieldAsync()).FieldId);
        Assert.Contains(AppliedPrompt(contract, "Stadt", "Berlin"), spokenTexts);
        Assert.Contains(AppliedPrompt(contract, "Notiz", "Park"), spokenTexts);
        VerifyOutcome(commandTelemetry, session, TelemetryAmbiguityResults.Accepted, "cityField");
        VerifyOutcome(commandTelemetry, session, TelemetryAmbiguityResults.Accepted, "noteField");
    }

    private static string AppliedPrompt(FormContract contract, string field, string value)
        => FormAdditionalFieldProposalPromptBuilder.GetAppliedPrompt(contract, "de", field, value, PolitenessLevel.Formal);
}
