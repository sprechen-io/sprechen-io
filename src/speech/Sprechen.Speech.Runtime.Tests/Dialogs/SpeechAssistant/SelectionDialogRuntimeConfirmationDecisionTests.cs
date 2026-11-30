using Moq;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogRuntimeTestDefinition;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogRuntimeTestEvidence;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionDialogRuntimeEntryTests))]
public sealed class SelectionDialogRuntimeConfirmationDecisionTests
{
    [Theory]
    [InlineData(65)]
    [InlineData(68)]
    [InlineData(84)]
    [InlineData(85)]
    [InlineData(100)]
    public async Task ExecuteAsync_WhenInitialBoundConfirmationYesMeetsConfirmThreshold_Launches(
        int confirmationConfidence)
    {
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();

        capture.SetupRecording();
        capture.SetupTranscripts(
            new SpeechTranscript("eins", 98),
            new SpeechTranscript("ja", confirmationConfidence));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(ConfirmRecognizedCandidateAsync, CreateLaunch())));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:eins", result);
        Assert.Equal(
            ["announce", "confirmation-initial:eins"],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
    }

    [Fact]
    public async Task ExecuteAsync_WhenInitialBoundYesIsBelowThreshold_ClearerBoundYesAtThresholdLaunches()
    {
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();

        capture.SetupRecording();
        capture.SetupTranscripts(
            new SpeechTranscript("eins", 98),
            new SpeechTranscript("ja", 64),
            new SpeechTranscript("ja", 65));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(ConfirmRecognizedCandidateAsync, CreateLaunch())));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:eins", result);
        Assert.Equal(
            [
                "announce",
                "confirmation-initial:eins",
                "confirmation-explicit:1:eins"
            ],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
    }

    [Fact]
    public async Task ExecuteAsync_WhenInitialConfirmationYesIsLow_RequiresExactCandidateTarget()
    {
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var trace = new RecordingSpeechAssistantTrace();

        capture.SetupRecording();
        capture.SetupTranscripts(
            new SpeechTranscript("eins", 98),
            new SpeechTranscript("ja", 64),
            new SpeechTranscript("eins", 65));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(ConfirmRecognizedCandidateAsync, CreateLaunch()),
                trace: CreateTrace(trace, "selection-repair")));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:eins", result);
        Assert.Equal(
            [
                "announce",
                "confirmation-initial:eins",
                "confirmation-explicit:1:eins"
            ],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
        Assert.Equal(
            [
                "catalog-selection event=prompt_scheduled promptId=selection.announce promptSha256=" +
                ComputePromptSha256("announce"),
                "catalog-selection event=candidates_matched candidateIds=[eins]",
                "catalog-selection event=candidate_chosen candidateId=eins",
                "catalog-selection event=prompt_scheduled promptId=selection.confirmation.initial candidateId=eins stage=Initial promptSha256=" +
                ComputePromptSha256("confirmation-initial:eins"),
                "catalog-selection event=confirmation_repair_requested candidateId=eins stage=ExplicitAuthorization confidence=64 intent=ConfirmYes competingEvidence=False",
                "catalog-selection event=prompt_scheduled promptId=selection.confirmation.explicitAuthorization candidateId=eins stage=ExplicitAuthorization promptSha256=" +
                ComputePromptSha256("confirmation-explicit:1:eins"),
                "catalog-selection event=confirmation_accepted candidateId=eins stage=ExplicitAuthorization confidence=65 intent=OpenCandidate competingEvidence=False",
                "catalog-selection event=selection_launch candidateId=eins"
            ],
            trace.Entries
                .Where(static entry => entry.Message.StartsWith("catalog-selection event=", StringComparison.Ordinal))
                .Select(static entry => entry.Message)
                .ToArray());
    }

    [Fact]
    public async Task ExecuteAsync_WhenInitialConfirmationYesHasMissingConfidence_RetriesThenHighYesLaunches()
    {
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();

        capture.SetupRecording();
        capture.SetupTranscripts(
            new SpeechTranscript("eins", 98),
            new SpeechTranscript("ja", ConfidencePercent: null),
            new SpeechTranscript("ja", 98));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(ConfirmRecognizedCandidateAsync, CreateLaunch())));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:eins", result);
        Assert.Equal(
            [
                "announce",
                "confirmation-initial:eins",
                "confirmation-verification-unavailable:eins"
            ],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
    }

    [Fact]
    public async Task ExecuteAsync_WhenConfirmationConfidenceIsMissingTwice_UsesVerificationTerminal()
    {
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();

        capture.SetupRecording();
        capture.SetupTranscripts(
            new SpeechTranscript("eins", 98),
            new SpeechTranscript("ja", ConfidencePercent: null),
            new SpeechTranscript("ja", ConfidencePercent: null));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(
                    onListeningInputAsync: ConfirmRecognizedCandidateAsync,
                    createCancelledResult: ProjectCancellationReason)));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("cancelled:ConfirmationVerificationFailed", result);
        Assert.Equal(
            [
                "announce",
                "confirmation-initial:eins",
                "confirmation-verification-unavailable:eins",
                "confirmation-verification-failed:eins"
            ],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
        capture.Recognition.Verify(
            client => client.SpeechToTextAsync(
                capture.Utterance,
                "de",
                It.IsAny<RecognitionProfile>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<SpeechKeyterms?>()),
            Times.Exactly(3));
    }

    [Fact]
    public async Task ExecuteAsync_WhenWrongExplicitTargetsSpanFreshCandidates_UsesRepairTerminal()
    {
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();

        capture.SetupRecording();
        capture.SetupTranscripts(
            new SpeechTranscript("eins", 98),
            new SpeechTranscript("ja", 64),
            new SpeechTranscript("falsch", 98),
            new SpeechTranscript("zwei", 98),
            new SpeechTranscript("ja", 64),
            new SpeechTranscript("falsch", 98));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(
                    onListeningInputAsync: ConfirmRecognizedCandidateAsync,
                    createCancelledResult: ProjectCancellationReason)));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("cancelled:ConfirmationRepairExhausted", result);
        Assert.Equal(
            [
                "announce",
                "confirmation-initial:eins",
                "confirmation-explicit:1:eins",
                "confirmation-not-opened:eins",
                "confirmation-initial:zwei",
                "confirmation-explicit:2:zwei",
                "confirmation-repair-exhausted:zwei"
            ],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
    }

    [Fact]
    public async Task ExecuteAsync_WhenConfirmationIsCancelled_UsesUserCancelledReason()
    {
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();

        capture.SetupRecording();
        capture.SetupTranscripts(
            new SpeechTranscript("eins", 98),
            new SpeechTranscript("abbrechen", 98));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(
                    onListeningInputAsync: ConfirmRecognizedCandidateAsync,
                    createCancelledResult: ProjectCancellationReason)));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("cancelled:UserCancelled", result);
        Assert.Equal(
            [
                "announce",
                "confirmation-initial:eins",
                "confirmation-cancel:eins"
            ],
            textToSpeechPlayer.Calls.Select(static call => call.Text).ToArray());
    }
}
