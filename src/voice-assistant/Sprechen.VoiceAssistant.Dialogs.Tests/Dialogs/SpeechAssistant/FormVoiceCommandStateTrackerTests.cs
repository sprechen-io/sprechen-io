using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandStateTrackerTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandStateTrackerTests))]
public sealed class FormVoiceCommandFieldGroupStateTests
{
    [Fact]
    public void FieldGroupPromptState_TracksIntroCompletionAndNextGroupEntry()
    {
        var state = new FormVoiceCommandFieldGroupPromptState();

        Assert.True(state.ShouldAnnounceFieldGroupIntro("group-a"));

        state.BeginFieldPrompt("group-a");

        Assert.Equal(DialogMacroStateIds.FieldLoop, state.CurrentMacroState);
        Assert.False(state.ShouldAnnounceFieldGroupIntro("group-a"));
        Assert.True(state.ShouldAnnounceFieldGroupIntro("group-b"));
    }

    [Fact]
    public void RecordSubmitted_FromFieldGroupIntro_TransitionsToSubmittedWithoutThrowing()
    {
        var state = new FormVoiceCommandFieldGroupPromptState();

        Assert.Equal(DialogMacroStateIds.FieldGroupIntro, state.CurrentMacroState);

        state.RecordSubmitted();

        Assert.Equal(DialogMacroStateIds.Submitted, state.CurrentMacroState);
    }

    [Fact]
    public void RecordSubmitted_FromFieldLoop_TransitionsToSubmitted()
    {
        var state = new FormVoiceCommandFieldGroupPromptState();
        state.BeginFieldPrompt("group-a");
        Assert.Equal(DialogMacroStateIds.FieldLoop, state.CurrentMacroState);

        state.RecordSubmitted();

        Assert.Equal(DialogMacroStateIds.Submitted, state.CurrentMacroState);
    }

    [Fact]
    public void BeginFieldPrompt_CompletesFieldGroupIntroAndEmitsPrompting()
    {
        var (tracker, telemetry) = CreateStrictTracker("session-1", DialogStates.Prompting);

        tracker.BeginFieldPrompt("group-a");

        Assert.Equal(DialogMacroStateIds.FieldLoop, tracker.CurrentMacroState);
        Assert.Equal(DialogMicroStateIds.Prompting, tracker.CurrentMicroState);
        Assert.Equal(DialogStates.Prompting, tracker.CurrentTelemetryState);
        telemetry.VerifyAll();
    }

    [Fact]
    public void ShouldAnnounceFieldGroupIntro_IsTrueOnlyForRealFieldGroupEntries()
    {
        var tracker = CreateLooseTracker("session-entry");

        Assert.True(tracker.ShouldAnnounceFieldGroupIntro("group-a"));

        tracker.BeginFieldPrompt("group-a");

        Assert.False(tracker.ShouldAnnounceFieldGroupIntro("group-a"));
        Assert.True(tracker.ShouldAnnounceFieldGroupIntro("group-b"));
    }

    [Fact]
    public void RecordAutoAdvanceToNextGroup_ReentersFieldLoopOnNextPrompt()
    {
        var (tracker, telemetry) = CreateStrictTracker(
            "session-3",
            DialogStates.Prompting,
            DialogStates.Listening,
            DialogStates.Interpreting,
            DialogStates.Validating,
            DialogStates.Confirmation,
            DialogStates.Prompting);

        AdvanceToConfirmation(tracker, "group-a");
        tracker.RecordAutoAdvanceToNextGroup("group-b");
        tracker.BeginFieldPrompt("group-b");

        Assert.Equal(DialogMacroStateIds.FieldLoop, tracker.CurrentMacroState);
        Assert.Equal(DialogMicroStateIds.Prompting, tracker.CurrentMicroState);
        Assert.Equal(DialogStates.Prompting, tracker.CurrentTelemetryState);
        telemetry.VerifyAll();
    }

    [Fact]
    public void RecordSubmitted_TransitionsMacroStateToSubmitted()
    {
        var (tracker, telemetry) = CreateStrictTracker("session-4", DialogStates.Prompting);
        tracker.BeginFieldPrompt("group-a");

        tracker.RecordSubmitted();

        Assert.Equal(DialogMacroStateIds.Submitted, tracker.CurrentMacroState);
        telemetry.VerifyAll();
    }
}

[Collection(nameof(FormVoiceCommandStateTrackerTests))]
public sealed class FormVoiceCommandStateTrackerTests
{
    [Fact]
    public void MainFieldFlow_TracksMicroStatesThroughConfirmation()
    {
        var (tracker, telemetry) = CreateStrictTracker(
            "session-2",
            DialogStates.Prompting,
            DialogStates.Listening,
            DialogStates.Interpreting,
            DialogStates.Validating,
            DialogStates.Confirmation);

        AdvanceToConfirmation(tracker, "group-a");
        tracker.CompleteConfirmedField();

        Assert.Null(tracker.CurrentMicroState);
        Assert.Equal(DialogMacroStateIds.FieldLoop, tracker.CurrentMacroState);
        Assert.Equal(DialogStates.Confirmation, tracker.CurrentTelemetryState);
        telemetry.VerifyAll();
    }

    [Fact]
    public void BeginListening_WhenAlreadyListening_ReArmsWithoutThrowing()
    {
        var tracker = CreateLooseTracker("session-listen-rearm");

        AdvanceToListening(tracker, "group-a");
        tracker.BeginListening();

        Assert.Equal(DialogMicroStateIds.Listening, tracker.CurrentMicroState);
    }

    [Fact]
    public void BeginListening_WhenPromptWasSkipped_Throws()
    {
        var tracker = CreateLooseTracker("session-5");

        var exception = Assert.Throws<InvalidOperationException>(() => tracker.BeginListening());

        Assert.Contains("Dialog micro state is not set", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void BeginFieldConfirmation_WhenValidationWasSkipped_Throws()
    {
        var tracker = CreateLooseTracker("session-6");

        AdvanceToInterpretation(tracker, "group-a");

        var exception = Assert.Throws<InvalidOperationException>(() => tracker.BeginFieldConfirmation());

        Assert.Contains("Unsupported dialog micro transition", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void CompleteConfirmedField_WhenConfirmationWasSkipped_Throws()
    {
        var tracker = CreateLooseTracker("session-7");

        tracker.BeginFieldPrompt("group-a");

        var exception = Assert.Throws<InvalidOperationException>(() => tracker.CompleteConfirmedField());

        Assert.Contains("Unsupported dialog micro transition", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("prompting")]
    [InlineData("error-prompt")]
    [InlineData("confirmation")]
    [InlineData("repair")]
    [InlineData("unset")]
    public void BeginValidation_FromIllegalSources_Throws(string source)
    {
        var tracker = CreateLooseTracker($"session-validate-from-{source}");
        DriveTrackerToIllegalValidationSource(tracker, source);

        var exception = Assert.Throws<InvalidOperationException>(tracker.BeginValidation);

        Assert.Contains(
            source == "unset" ? "Dialog micro state is not set" : "Unsupported dialog micro transition",
            exception.Message,
            StringComparison.Ordinal);
    }

    private static void DriveTrackerToIllegalValidationSource(FormVoiceCommandStateTracker tracker, string source)
    {
        if (source == "unset")
        {
            return;
        }

        tracker.BeginFieldPrompt("group-a");
        if (source == "prompting")
        {
            return;
        }

        tracker.BeginListening();
        tracker.BeginInterpretation();
        if (source == "error-prompt")
        {
            tracker.BeginErrorPrompt();
            return;
        }

        tracker.BeginValidation();
        tracker.BeginFieldConfirmation();
        if (source == "confirmation")
        {
            return;
        }

        if (source == "repair")
        {
            tracker.BeginFieldRepair();
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(source), source, "Unknown illegal validation source.");
    }
}

[Collection(nameof(FormVoiceCommandStateTrackerTests))]
public sealed class FormVoiceCommandFieldTurnRetryStateTests
{
    [Fact]
    public void RecordNoInputTimeout_ReentersPromptingAndAllowsRetryCapture()
    {
        var (tracker, telemetry) = CreateStrictTracker(
            "session-8",
            DialogStates.Prompting,
            DialogStates.Listening,
            DialogStates.Prompting,
            DialogStates.Listening);

        AdvanceToListening(tracker, "group-a");
        tracker.RecordNoInputTimeout();
        AdvanceToListening(tracker, "group-a");

        Assert.Equal(DialogMicroStateIds.Listening, tracker.CurrentMicroState);
        Assert.Equal(DialogStates.Listening, tracker.CurrentTelemetryState);
        telemetry.VerifyAll();
    }

    [Fact]
    public void BeginFieldRepair_AllowsRetryListeningWithoutPromptReset()
    {
        // Der erneute Aufnahmeversuch durchläuft nach Confirmation die Zustände Repair und Prompting.
        var (tracker, telemetry) = CreateStrictTracker(
            "session-9",
            DialogStates.Prompting,
            DialogStates.Listening,
            DialogStates.Interpreting,
            DialogStates.Validating,
            DialogStates.Confirmation,
            DialogStates.Repair,
            DialogStates.Listening);

        AdvanceToConfirmation(tracker, "group-a");
        tracker.BeginFieldRepair();
        AdvanceToListening(tracker, "group-a");

        Assert.Equal(DialogMicroStateIds.Listening, tracker.CurrentMicroState);
        Assert.Equal(DialogStates.Listening, tracker.CurrentTelemetryState);
        telemetry.VerifyAll();
    }

    [Fact]
    public void BeginFieldPromptRestart_PreparesRetryWithoutHiddenReset()
    {
        var (tracker, telemetry) = CreateStrictTracker(
            "session-10",
            DialogStates.Prompting,
            DialogStates.Listening,
            DialogStates.Interpreting,
            DialogStates.Prompting,
            DialogStates.Listening);

        AdvanceToInterpretation(tracker, "group-a");
        tracker.BeginFieldPromptRestart();
        AdvanceToListening(tracker, "group-a");

        Assert.Equal(DialogMicroStateIds.Listening, tracker.CurrentMicroState);
        Assert.Equal(DialogStates.Listening, tracker.CurrentTelemetryState);
        telemetry.VerifyAll();
    }

    [Fact]
    public void BeginValidation_AfterErrorPromptRelisten_ReachesValidating()
    {
        // Nach einer unverstandenen Eingabe steht die nächste Aufnahme im Zuhören.
        // Die Wertübernahme muss über den modellierten Sprachzugang in die Prüfung gelangen.
        var tracker = CreateLooseTracker("session-error-relisten");

        AdvanceToInterpretation(tracker, "group-a");
        tracker.BeginErrorPrompt();
        tracker.BeginListening();
        Assert.Equal(DialogMicroStateIds.Listening, tracker.CurrentMicroState);

        tracker.BeginValidation();

        Assert.Equal(DialogMicroStateIds.Validating, tracker.CurrentMicroState);
        Assert.Equal(DialogStates.Validating, tracker.CurrentTelemetryState);
    }
}

[Collection(nameof(FormVoiceCommandStateTrackerTests))]
public sealed class FormVoiceCommandStructuralTeachingStateTests
{
    [Fact]
    public void StructuralTeachingReteachMarker_ConsumesOnlyTheMatchingFieldAndThenClears()
    {
        var tracker = CreateLooseTracker("session-reteach");

        tracker.ArmStructuralTeachingReteach("field-a");

        Assert.False(tracker.ConsumeStructuralTeachingReteach("field-b"));
        Assert.False(tracker.ConsumeStructuralTeachingReteach(" field-a "));
        Assert.True(tracker.ConsumeStructuralTeachingReteach("field-a"));
        Assert.False(tracker.ConsumeStructuralTeachingReteach("field-a"));
    }

    [Fact]
    public void StructuralTeachingReteachMarker_ReArmOverwritesThePendingField()
    {
        var tracker = CreateLooseTracker("session-reteach-overwrite");

        tracker.ArmStructuralTeachingReteach("field-a");
        tracker.ArmStructuralTeachingReteach("field-b");

        Assert.False(tracker.ConsumeStructuralTeachingReteach("field-a"));
        Assert.True(tracker.ConsumeStructuralTeachingReteach("field-b"));
    }
}
