using Moq;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogRuntimeTestCapture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogRuntimeTestDefinition;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogRuntimeTestEvidence;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogRuntimeTestPrompts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionDialogRuntimeEntryTests))]
public sealed class SelectionDialogRuntimeLaunchTests
{
    [Fact]
    public async Task ExecuteAsync_WhenSingleItemHandlerExists_UsesSingleItemPath()
    {
        var captureClient = new Mock<ISpeechCaptureClient>(MockBehavior.Strict);
        var recognitionClient = new Mock<ISpeechRecognitionClient>(MockBehavior.Strict);
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var trace = new RecordingSpeechAssistantTrace();
        SelectionCandidate<string>? singleCandidate = null;
        SelectionDialogTurnSnapshot<string>? singleTurn = null;
        var definition = CreateDefinition(
            CreateSpeechTurnRunner(captureClient.Object, recognitionClient.Object, textToSpeechPlayer),
            ["item-1"],
            outcomes: CreateOutcomes(
                singleItemLaunch: CreateLaunch(
                    buildPrompt: (candidate, _) => SelectionDialogPrompt.FromText(
                        $"single-launch:{candidate.Item}"),
                    projectResult: (candidate, snapshot) =>
                    {
                        singleCandidate = candidate;
                        singleTurn = snapshot;
                        return $"single:{candidate.Item}";
                    })),
            trace: CreateTrace(trace, "single-launch"),
            isoCode: "en");
        var runtime = new SelectionDialogRuntime<string, string>(definition);

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("single:item-1", result);
        Assert.NotNull(singleTurn);
        Assert.Same(definition.Settings.InitialCandidates, singleTurn.InitialCandidates);
        Assert.Same(definition.Settings.InitialCandidates, singleTurn.VisibleCandidates);
        Assert.Same(definition.Settings.InitialCandidates[0], singleCandidate);
        Assert.Equal(SelectionRevision.Initial, Assert.IsType<SelectionCandidate<string>>(singleCandidate).Revision);
        var launchCall = Assert.Single(textToSpeechPlayer.Calls);
        Assert.Equal("single-launch:item-1", launchCall.Text);
        Assert.Equal(
            [
                "catalog-selection event=candidates_matched candidateIds=[item-1]",
                "catalog-selection event=candidate_chosen candidateId=item-1",
                "catalog-selection event=prompt_scheduled promptId=selection.launch candidateId=item-1 promptSha256=" +
                ComputePromptSha256(launchCall.Text),
                "catalog-selection event=selection_launch candidateId=item-1"
            ],
            trace.Entries
                .Where(static entry => entry.Message.StartsWith("catalog-selection event=", StringComparison.Ordinal))
                .Select(static entry => entry.Message)
                .ToArray());
        captureClient.VerifyNoOtherCalls();
        recognitionClient.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_WhenListeningLaunchesSelection_ProjectsSelectedResultAfterLaunchPrompt()
    {
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();

        capture.SetupRecording();
        capture.SetupRecognition()
            .ReturnsAsync(new SpeechTranscript("eins", 98));

        SelectionDialogTurnSnapshot<string>? announcingTurn = null;
        SelectionDialogTurnSnapshot<string>? listeningTurn = null;
        SelectionDialogTurnSnapshot<string>? selectedTurn = null;
        var definition = CreateDefinition(
            capture.CreateTurnRunner(textToSpeechPlayer),
            ["eins", "zwei"],
            outcomes: CreateOutcomes(
                onListeningInputAsync: (transcript, snapshot, _, _) =>
                {
                    listeningTurn = snapshot;
                    return Task.FromResult(
                        CreateSelectionStep(SelectionDialogPhase.Launch, snapshot, transcript, spokenPrompt: null));
                },
                selectedLaunch: CreateLaunch(
                    buildPrompt: (selected, _) => SelectionDialogPrompt.FromText(
                        $"launch:{selected.Item}"),
                    projectResult: (selected, snapshot) =>
                    {
                        selectedTurn = snapshot;
                        return $"selected:{selected.Item}";
                    })),
            prompts: CreatePrompts(
                onAnnouncingPromptSnapshot: snapshot => announcingTurn = snapshot));
        var runtime = new SelectionDialogRuntime<string, string>(definition);

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:eins", result);
        Assert.NotNull(announcingTurn);
        Assert.NotNull(listeningTurn);
        Assert.NotNull(selectedTurn);
        Assert.Same(definition.Settings.InitialCandidates, announcingTurn.VisibleCandidates);
        Assert.Same(announcingTurn.VisibleCandidates, listeningTurn.VisibleCandidates);
        Assert.Same(listeningTurn.VisibleCandidates, selectedTurn.VisibleCandidates);
        Assert.Same(definition.Settings.InitialCandidates[0], selectedTurn.SelectedCandidate);
        Assert.Equal(SelectionRevision.Initial, selectedTurn.Revision);
        Assert.Collection(
            textToSpeechPlayer.Calls,
            call =>
            {
                Assert.Equal("announce", call.Text);
                Assert.Equal("de", call.LanguageCode);
            },
            call =>
            {
                Assert.Equal("launch:eins", call.Text);
                Assert.Equal("de", call.LanguageCode);
            });
    }

    [Fact]
    public async Task ExecuteAsync_WhenLaunchPlaybackStarts_PromptEvidenceAlreadyExists()
    {
        var captureClient = new Mock<ISpeechCaptureClient>(MockBehavior.Strict);
        var recognitionClient = new Mock<ISpeechRecognitionClient>(MockBehavior.Strict);
        var trace = new RecordingSpeechAssistantTrace();
        var textToSpeechPlayer = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);
        textToSpeechPlayer
            .Setup(player => player.SpeakAsync(
                "launch:eins",
                "de",
                DefaultInteractionSettings.SpeechRate,
                SpokenAnnouncementKind.Prompt,
                It.IsAny<CancellationToken>()))
            .Callback(() => Assert.Contains(
                trace.Entries,
                entry => entry.Message ==
                    "catalog-selection event=prompt_scheduled promptId=selection.launch candidateId=eins promptSha256=" +
                    ComputePromptSha256("launch:eins")))
            .Returns(Task.CompletedTask);

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                CreateSpeechTurnRunner(captureClient.Object, recognitionClient.Object, textToSpeechPlayer.Object),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(
                    onListeningInputAsync: LaunchRecognizedCandidateAsync,
                    selectedLaunch: CreateLaunch(
                        buildPrompt: (selected, _) => SelectionDialogPrompt.FromText(
                            $"launch:{selected.Item}"))),
                initialListeningTranscript: new SpeechTranscript("eins", ConfidencePercent: 98),
                trace: CreateTrace(trace, "launch-order")));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:eins", result);
        Assert.Equal(
            "catalog-selection event=selection_launch candidateId=eins",
            trace.Entries[^1].Message);
        textToSpeechPlayer.VerifyAll();
    }

    [Fact]
    public async Task ExecuteAsync_WhenLaunchPlaybackFails_DoesNotProjectOrTraceLaunch()
    {
        var trace = new RecordingSpeechAssistantTrace();
        var textToSpeechPlayer = new ThrowingTextToSpeechPlayer();
        var resultProjectionCalled = false;
        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                CreateSpeechTurnRunner(
                    Mock.Of<ISpeechCaptureClient>(),
                    Mock.Of<ISpeechRecognitionClient>(),
                    textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(
                    onListeningInputAsync: LaunchRecognizedCandidateAsync,
                    selectedLaunch: CreateLaunch(
                        buildPrompt: (_, _) => SelectionDialogPrompt.FromText("launch"),
                        projectResult: (selected, _) =>
                        {
                            resultProjectionCalled = true;
                            return $"selected:{selected.Item}";
                        })),
                initialListeningTranscript: new SpeechTranscript("eins", ConfidencePercent: 98),
                trace: CreateTrace(trace, "launch-tts-failure")));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => runtime.ExecuteAsync(CancellationToken.None));

        Assert.Equal(1, textToSpeechPlayer.AttemptCount);
        Assert.False(resultProjectionCalled);
        Assert.Contains(
            trace.Entries,
            entry => entry.Message.Contains("promptId=selection.launch", StringComparison.Ordinal));
        Assert.DoesNotContain(
            trace.Entries,
            entry => entry.Message.Contains("event=selection_launch", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenLaunchResultProjectionFails_DoesNotTraceLaunch()
    {
        var trace = new RecordingSpeechAssistantTrace();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                CreateSpeechTurnRunner(
                    Mock.Of<ISpeechCaptureClient>(),
                    Mock.Of<ISpeechRecognitionClient>(),
                    textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(
                    onListeningInputAsync: LaunchRecognizedCandidateAsync,
                    selectedLaunch: CreateLaunch(
                        buildPrompt: (_, _) => SelectionDialogPrompt.FromText("launch"),
                        projectResult: (_, _) => throw new InvalidOperationException("Synthetic projection failure."))),
                initialListeningTranscript: new SpeechTranscript("eins", ConfidencePercent: 98),
                trace: CreateTrace(trace, "launch-result-failure")));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => runtime.ExecuteAsync(CancellationToken.None));

        Assert.Equal("launch", Assert.Single(textToSpeechPlayer.Calls).Text);
        Assert.DoesNotContain(
            trace.Entries,
            entry => entry.Message.Contains("event=selection_launch", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenLaunchStepCarriesSpokenPrompt_RejectsBeforePlaybackAndProjection()
    {
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var resultProjectionCalled = false;
        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                CreateSpeechTurnRunner(
                    Mock.Of<ISpeechCaptureClient>(),
                    Mock.Of<ISpeechRecognitionClient>(),
                    textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(
                    onListeningInputAsync: (transcript, snapshot, _, _) => Task.FromResult(
                        CreateSelectionStep(
                            SelectionDialogPhase.Launch,
                            snapshot,
                            transcript,
                            SelectionDialogPrompt.FromText("duplicate-launch"))),
                    selectedLaunch: CreateLaunch(
                        buildPrompt: (_, _) => SelectionDialogPrompt.FromText("canonical-launch"),
                        projectResult: (_, _) =>
                        {
                            resultProjectionCalled = true;
                            return "selected";
                        })),
                initialListeningTranscript: new SpeechTranscript("eins", ConfidencePercent: 98)));

        await Assert.ThrowsAsync<SelectionCandidateStateException>(
            () => runtime.ExecuteAsync(CancellationToken.None));

        Assert.Empty(textToSpeechPlayer.Calls);
        Assert.False(resultProjectionCalled);
    }

    [Fact]
    public async Task ExecuteAsync_WhenCallerCancelsDuringLaunchPlayback_DoesNotProjectOrTraceLaunch()
    {
        using var cancellation = new CancellationTokenSource();
        var trace = new RecordingSpeechAssistantTrace();
        var resultProjectionCalled = false;
        var textToSpeechPlayer = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);
        textToSpeechPlayer
            .Setup(player => player.SpeakAsync(
                "launch",
                "de",
                DefaultInteractionSettings.SpeechRate,
                SpokenAnnouncementKind.Prompt,
                cancellation.Token))
            .Callback(cancellation.Cancel)
            .Returns(Task.CompletedTask);
        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                CreateSpeechTurnRunner(
                    Mock.Of<ISpeechCaptureClient>(),
                    Mock.Of<ISpeechRecognitionClient>(),
                    textToSpeechPlayer.Object),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(
                    onListeningInputAsync: LaunchRecognizedCandidateAsync,
                    selectedLaunch: CreateLaunch(
                        buildPrompt: (_, _) => SelectionDialogPrompt.FromText("launch"),
                        projectResult: (_, _) =>
                        {
                            resultProjectionCalled = true;
                            return "selected";
                        })),
                initialListeningTranscript: new SpeechTranscript("eins", ConfidencePercent: 98),
                trace: CreateTrace(trace, "launch-cancelled")));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => runtime.ExecuteAsync(cancellation.Token));

        Assert.False(resultProjectionCalled);
        Assert.DoesNotContain(
            trace.Entries,
            entry => entry.Message.Contains("event=selection_launch", StringComparison.Ordinal));
        textToSpeechPlayer.VerifyAll();
    }
}
