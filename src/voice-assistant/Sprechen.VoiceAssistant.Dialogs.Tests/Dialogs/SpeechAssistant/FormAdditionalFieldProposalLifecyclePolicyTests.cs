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
        var revisionBefore = interpreter.MutableState.StateRevision;

        var adoption = await interpreter.CommitAdditionalFieldProposalAsync(
            new FormAdditionalFieldProposalCommitToken("unknown-proposal"));

        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Unavailable, adoption.Status);
        Assert.Equal(0, adoption.CommitRevision);
        Assert.Equal(revisionBefore, interpreter.MutableState.StateRevision);
    }

    [Fact]
    public async Task Commit_WhenApplied_PublishesExactlyOneRevisionAndReportsIt()
    {
        var interpreter = CreateInterpreter(CreateContract());
        var preparation = await interpreter.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());
        var revisionBefore = interpreter.MutableState.StateRevision;

        var adoption = await interpreter.CommitAdditionalFieldProposalAsync(preparation.CommitToken!);

        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Applied, adoption.Status);
        Assert.Equal(revisionBefore + 1, interpreter.MutableState.StateRevision);
        Assert.Equal(interpreter.MutableState.StateRevision, adoption.CommitRevision);
        Assert.Equal("Berlin", (await interpreter.GetValuesSnapshotAsync())["city"]);
    }

    [Fact]
    public async Task Commit_WhenReplayed_SecondAttemptReturnsUnavailableAndWritesNothingMore()
    {
        var interpreter = CreateInterpreter(CreateContract());
        var preparation = await interpreter.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());
        var firstAdoption = await interpreter.CommitAdditionalFieldProposalAsync(preparation.CommitToken!);
        var revisionAfterFirst = interpreter.MutableState.StateRevision;

        var secondAdoption = await interpreter.CommitAdditionalFieldProposalAsync(preparation.CommitToken!);

        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Applied, firstAdoption.Status);
        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Unavailable, secondAdoption.Status);
        Assert.Equal(revisionAfterFirst, interpreter.MutableState.StateRevision);
    }

    [Fact]
    public async Task Commit_AfterAbandon_ReturnsUnavailableAndLeavesTheFormUnchanged()
    {
        var interpreter = CreateInterpreter(CreateContract());
        var preparation = await interpreter.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());
        var revisionBefore = interpreter.MutableState.StateRevision;

        await interpreter.AbandonAdditionalFieldProposalAsync(preparation.CommitToken!);
        var adoption = await interpreter.CommitAdditionalFieldProposalAsync(preparation.CommitToken!);

        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Unavailable, adoption.Status);
        Assert.Equal(revisionBefore, interpreter.MutableState.StateRevision);
        Assert.False((await interpreter.GetValuesSnapshotAsync()).ContainsKey("city"));
    }

    [Fact]
    public async Task Abandon_IsRepeatableAndLeavesStateRevisionUnchanged()
    {
        var interpreter = CreateInterpreter(CreateContract());
        var preparation = await interpreter.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());
        var revisionBefore = interpreter.MutableState.StateRevision;

        await interpreter.AbandonAdditionalFieldProposalAsync(preparation.CommitToken!);
        await interpreter.AbandonAdditionalFieldProposalAsync(preparation.CommitToken!);
        await interpreter.AbandonAdditionalFieldProposalAsync(
            new FormAdditionalFieldProposalCommitToken("never-issued"));

        Assert.Equal(revisionBefore, interpreter.MutableState.StateRevision);
    }

    [Fact]
    public async Task Commit_WhenTheFormChangedAfterThePreparation_ReturnsUnavailableAndWritesNothing()
    {
        var interpreter = CreateInterpreter(CreateContract());
        var preparation = await interpreter.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());

        // Die Eingabe im aktuellen Feld erhöht die Zustandsrevision.
        // Der zuvor vorbereitete Vorschlag bezieht sich damit auf einen veralteten Stand.
        Assert.True((await interpreter.TryApplyTranscriptAsync("Max Mustermann")).ValueCaptured);
        var revisionBefore = interpreter.MutableState.StateRevision;

        var adoption = await interpreter.CommitAdditionalFieldProposalAsync(preparation.CommitToken!);

        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Unavailable, adoption.Status);
        Assert.Equal(revisionBefore, interpreter.MutableState.StateRevision);
        Assert.False((await interpreter.GetValuesSnapshotAsync()).ContainsKey("city"));
    }

    [Fact]
    public async Task Commit_WhenTwoCandidatesAreAppliedInSequence_SecondUsesTheFirstRevisionAsBaseline()
    {
        var interpreter = CreateInterpreter(CreateContract());
        var cityPreparation = await interpreter.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());
        var cityAdoption = await interpreter.CommitAdditionalFieldProposalAsync(cityPreparation.CommitToken!);
        var revisionAfterCity = interpreter.MutableState.StateRevision;

        var notePreparation = await interpreter.PrepareAdditionalFieldProposalAsync(CreateNoteCandidate());
        var noteAdoption = await interpreter.CommitAdditionalFieldProposalAsync(notePreparation.CommitToken!);

        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Applied, cityAdoption.Status);
        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Applied, noteAdoption.Status);
        Assert.Equal(revisionAfterCity + 1, interpreter.MutableState.StateRevision);
        Assert.Equal(interpreter.MutableState.StateRevision, noteAdoption.CommitRevision);
        var values = await interpreter.GetValuesSnapshotAsync();
        Assert.Equal("Berlin", values["city"]);
        Assert.Equal("Park", values["note"]);
        Assert.Equal("nameField", await interpreter.GetFocusedFieldIdAsync());
    }

    [Fact]
    public async Task Commit_WhenSecondCandidateWasPreparedAgainstTheSameRevision_ReturnsUnavailableAfterTheFirstApply()
    {
        var interpreter = CreateInterpreter(CreateContract());
        var cityPreparation = await interpreter.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());
        var notePreparation = await interpreter.PrepareAdditionalFieldProposalAsync(CreateNoteCandidate());
        var revisionBefore = interpreter.MutableState.StateRevision;

        var cityAdoption = await interpreter.CommitAdditionalFieldProposalAsync(cityPreparation.CommitToken!);
        var noteAdoption = await interpreter.CommitAdditionalFieldProposalAsync(notePreparation.CommitToken!);

        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Applied, cityAdoption.Status);
        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.Unavailable, noteAdoption.Status);
        Assert.Equal(revisionBefore + 1, interpreter.MutableState.StateRevision);
        var values = await interpreter.GetValuesSnapshotAsync();
        Assert.Equal("Berlin", values["city"]);
        Assert.False(values.ContainsKey("note"));
        Assert.Equal("nameField", await interpreter.GetFocusedFieldIdAsync());
    }

    [Fact]
    public async Task Commit_WhenValidationRejectsTheValue_LeavesValuesFocusAndStateRevisionUnchanged()
    {
        var interpreter = CreateInterpreter(CreateContract(constrainCity: true));
        var preparation = await interpreter.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());
        var revisionBefore = interpreter.MutableState.StateRevision;
        var valuesBefore = await interpreter.GetValuesSnapshotAsync();
        var focusedBefore = await interpreter.GetFocusedFieldIdAsync();

        var adoption = await interpreter.CommitAdditionalFieldProposalAsync(preparation.CommitToken!);

        Assert.Equal(FormAdditionalFieldValueAdoptionStatus.BlockedByValidation, adoption.Status);
        Assert.Equal(0, adoption.CommitRevision);
        Assert.Equal(revisionBefore, interpreter.MutableState.StateRevision);
        Assert.Equal(valuesBefore, await interpreter.GetValuesSnapshotAsync());
        Assert.Equal(focusedBefore, await interpreter.GetFocusedFieldIdAsync());
        Assert.Empty(await interpreter.ValidateAllAsync());
    }
}
