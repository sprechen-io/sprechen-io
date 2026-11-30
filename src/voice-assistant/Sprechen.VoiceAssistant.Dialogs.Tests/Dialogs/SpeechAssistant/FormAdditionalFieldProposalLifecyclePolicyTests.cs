using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormAdditionalFieldProposalPolicyTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft den Vorschlagslebenszyklus: Übernahme, Verwerfen, Revision und Validierung.
/// </summary>
[Collection(nameof(FormAdditionalFieldProposalPolicyTests))]
public sealed class FormAdditionalFieldProposalLifecyclePolicyTests
{
    [Fact]
    public async Task Commit_WhenProposalIsUnknown_ReturnsUnavailableWithoutRevision()
    {
        var interpreter = CreateInterpreter(CreateContract());
        IFormDialogAdditionalFieldProposalRuntime proposals = interpreter;
        var revisionBefore = interpreter.MutableState.StateRevision;

        var adoption = await proposals.CommitAdditionalFieldProposalAsync(
            new FormAdditionalFieldProposalCommitToken("unknown-proposal"));

        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Unavailable, adoption.Status);
        Assert.Equal(0, adoption.CommitRevision);
        Assert.Equal(revisionBefore, interpreter.MutableState.StateRevision);
    }

    [Fact]
    public async Task Commit_WhenApplied_PublishesExactlyOneRevisionAndReportsIt()
    {
        var interpreter = CreateInterpreter(CreateContract());
        IFormDialogAdditionalFieldProposalRuntime proposals = interpreter;
        var preparation = await proposals.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());
        var revisionBefore = interpreter.MutableState.StateRevision;

        var adoption = await proposals.CommitAdditionalFieldProposalAsync(preparation.CommitToken!);

        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Applied, adoption.Status);
        Assert.Equal(revisionBefore + 1, interpreter.MutableState.StateRevision);
        Assert.Equal(interpreter.MutableState.StateRevision, adoption.CommitRevision);
        Assert.Equal("Berlin", (await ((IFormDialogTrustedValueState)interpreter).GetValuesSnapshotAsync())["city"]);
    }

    [Fact]
    public async Task Commit_WhenReplayed_SecondAttemptReturnsUnavailableAndWritesNothingMore()
    {
        var interpreter = CreateInterpreter(CreateContract());
        IFormDialogAdditionalFieldProposalRuntime proposals = interpreter;
        var preparation = await proposals.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());
        var firstAdoption = await proposals.CommitAdditionalFieldProposalAsync(preparation.CommitToken!);
        var revisionAfterFirst = interpreter.MutableState.StateRevision;

        var secondAdoption = await proposals.CommitAdditionalFieldProposalAsync(preparation.CommitToken!);

        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Applied, firstAdoption.Status);
        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Unavailable, secondAdoption.Status);
        Assert.Equal(revisionAfterFirst, interpreter.MutableState.StateRevision);
    }

    [Fact]
    public async Task Commit_AfterAbandon_ReturnsUnavailableAndLeavesTheFormUnchanged()
    {
        var interpreter = CreateInterpreter(CreateContract());
        IFormDialogAdditionalFieldProposalRuntime proposals = interpreter;
        var preparation = await proposals.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());
        var revisionBefore = interpreter.MutableState.StateRevision;

        await proposals.AbandonAdditionalFieldProposalAsync(preparation.CommitToken!);
        var adoption = await proposals.CommitAdditionalFieldProposalAsync(preparation.CommitToken!);

        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Unavailable, adoption.Status);
        Assert.Equal(revisionBefore, interpreter.MutableState.StateRevision);
        Assert.False((await ((IFormDialogTrustedValueState)interpreter).GetValuesSnapshotAsync()).ContainsKey("city"));
    }

    [Fact]
    public async Task Abandon_IsRepeatableAndLeavesStateRevisionUnchanged()
    {
        var interpreter = CreateInterpreter(CreateContract());
        IFormDialogAdditionalFieldProposalRuntime proposals = interpreter;
        var preparation = await proposals.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());
        var revisionBefore = interpreter.MutableState.StateRevision;

        await proposals.AbandonAdditionalFieldProposalAsync(preparation.CommitToken!);
        await proposals.AbandonAdditionalFieldProposalAsync(preparation.CommitToken!);
        await proposals.AbandonAdditionalFieldProposalAsync(
            new FormAdditionalFieldProposalCommitToken("never-issued"));

        Assert.Equal(revisionBefore, interpreter.MutableState.StateRevision);
    }

    [Fact]
    public async Task Commit_WhenTheFormChangedAfterThePreparation_ReturnsUnavailableAndWritesNothing()
    {
        var interpreter = CreateInterpreter(CreateContract());
        IFormDialogAdditionalFieldProposalRuntime proposals = interpreter;
        var preparation = await proposals.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());

        // Die Eingabe im aktuellen Feld erhöht die Zustandsrevision.
        // Der zuvor vorbereitete Vorschlag bezieht sich damit auf einen veralteten Stand.
        Assert.True((await ((IFormDialogValueCaptureInput)interpreter).TryApplyTranscriptAsync("Max Mustermann")).ValueCaptured);
        var revisionBefore = interpreter.MutableState.StateRevision;

        var adoption = await proposals.CommitAdditionalFieldProposalAsync(preparation.CommitToken!);

        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Unavailable, adoption.Status);
        Assert.Equal(revisionBefore, interpreter.MutableState.StateRevision);
        Assert.False((await ((IFormDialogTrustedValueState)interpreter).GetValuesSnapshotAsync()).ContainsKey("city"));
    }

    [Fact]
    public async Task Commit_WhenTwoCandidatesAreAppliedInSequence_SecondUsesTheFirstRevisionAsBaseline()
    {
        var interpreter = CreateInterpreter(CreateContract());
        IFormDialogAdditionalFieldProposalRuntime proposals = interpreter;
        var cityPreparation = await proposals.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());
        var cityAdoption = await proposals.CommitAdditionalFieldProposalAsync(cityPreparation.CommitToken!);
        var revisionAfterCity = interpreter.MutableState.StateRevision;

        var notePreparation = await proposals.PrepareAdditionalFieldProposalAsync(CreateNoteCandidate());
        var noteAdoption = await proposals.CommitAdditionalFieldProposalAsync(notePreparation.CommitToken!);

        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Applied, cityAdoption.Status);
        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Applied, noteAdoption.Status);
        Assert.Equal(revisionAfterCity + 1, interpreter.MutableState.StateRevision);
        Assert.Equal(interpreter.MutableState.StateRevision, noteAdoption.CommitRevision);
        var values = await ((IFormDialogTrustedValueState)interpreter).GetValuesSnapshotAsync();
        Assert.Equal("Berlin", values["city"]);
        Assert.Equal("Park", values["note"]);
        Assert.Equal("nameField", await ((IFormDialogSurfaceState)interpreter).GetFocusedFieldIdAsync());
    }

    [Fact]
    public async Task Commit_WhenSecondCandidateWasPreparedAgainstTheSameRevision_ReturnsUnavailableAfterTheFirstApply()
    {
        var interpreter = CreateInterpreter(CreateContract());
        IFormDialogAdditionalFieldProposalRuntime proposals = interpreter;
        var cityPreparation = await proposals.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());
        var notePreparation = await proposals.PrepareAdditionalFieldProposalAsync(CreateNoteCandidate());
        var revisionBefore = interpreter.MutableState.StateRevision;

        var cityAdoption = await proposals.CommitAdditionalFieldProposalAsync(cityPreparation.CommitToken!);
        var noteAdoption = await proposals.CommitAdditionalFieldProposalAsync(notePreparation.CommitToken!);

        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Applied, cityAdoption.Status);
        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Unavailable, noteAdoption.Status);
        Assert.Equal(revisionBefore + 1, interpreter.MutableState.StateRevision);
        var values = await ((IFormDialogTrustedValueState)interpreter).GetValuesSnapshotAsync();
        Assert.Equal("Berlin", values["city"]);
        Assert.False(values.ContainsKey("note"));
        Assert.Equal("nameField", await ((IFormDialogSurfaceState)interpreter).GetFocusedFieldIdAsync());
    }

    [Fact]
    public async Task Commit_WhenValidationRejectsTheValue_LeavesValuesFocusAndStateRevisionUnchanged()
    {
        var interpreter = CreateInterpreter(CreateContract(constrainCity: true));
        IFormDialogAdditionalFieldProposalRuntime proposals = interpreter;
        var preparation = await proposals.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());
        var revisionBefore = interpreter.MutableState.StateRevision;
        var valuesBefore = await ((IFormDialogTrustedValueState)interpreter).GetValuesSnapshotAsync();
        var focusedBefore = await ((IFormDialogSurfaceState)interpreter).GetFocusedFieldIdAsync();

        var adoption = await proposals.CommitAdditionalFieldProposalAsync(preparation.CommitToken!);

        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.BlockedByValidation, adoption.Status);
        Assert.Equal(0, adoption.CommitRevision);
        Assert.Equal(revisionBefore, interpreter.MutableState.StateRevision);
        Assert.Equal(valuesBefore, await ((IFormDialogTrustedValueState)interpreter).GetValuesSnapshotAsync());
        Assert.Equal(focusedBefore, await ((IFormDialogSurfaceState)interpreter).GetFocusedFieldIdAsync());
        Assert.Empty(await ((IFormDialogValidationInput)interpreter).ValidateAllAsync());
    }
}
