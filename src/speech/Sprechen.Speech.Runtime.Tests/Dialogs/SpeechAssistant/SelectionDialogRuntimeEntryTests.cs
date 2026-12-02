using Moq;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogRuntimeTestCapture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogRuntimeTestDefinition;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogRuntimeTestPrompts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SelectionDialogRuntimeEntryTests))]
public sealed class SelectionDialogRuntimeEntryTests
{
    [Fact]
    public void Constructor_PreservesTypedTranscriptTextAndConfidence()
    {
        var settings = new SelectionDialogExecutionSettings<string>(
            CreateSpeechTurnRunner(
                Mock.Of<ISpeechCaptureClient>(),
                Mock.Of<ISpeechRecognitionClient>(),
                new RecordingTextToSpeechPlayer()),
            "de",
            CreateInitialCandidateSnapshot(["Alpha"]),
            launchPolicy: new(
                DefaultInteractionSettings,
                MaxRetries: 2,
                NoInputTimeoutMs: 500),
            runContext: new(
                InitialListeningTranscript: new SpeechTranscript(" Alpha ", ConfidencePercent: 93)));

        Assert.Equal("Alpha", settings.InitialListeningTranscript);
        Assert.Equal(93, settings.InitialListeningSpeechTranscript?.ConfidencePercent);
    }

    [Fact]
    public async Task ExecuteAsync_WhenNoItems_SpeaksEmptyItemsPromptAndReturnsCancelled()
    {
        var captureClient = new Mock<ISpeechCaptureClient>(MockBehavior.Strict);
        var recognitionClient = new Mock<ISpeechRecognitionClient>(MockBehavior.Strict);
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        SelectionDialogTurnSnapshot<string>? emptyItemsTurn = null;
        var definition = CreateDefinition(
            CreateSpeechTurnRunner(captureClient.Object, recognitionClient.Object, textToSpeechPlayer),
            [],
            prompts: CreatePrompts(
                onEmptyItemsPromptSnapshot: snapshot => emptyItemsTurn = snapshot));
        var runtime = new SelectionDialogRuntime<string, string>(definition);

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("cancelled", result);
        Assert.NotNull(emptyItemsTurn);
        Assert.Same(definition.Settings.InitialCandidates, emptyItemsTurn.InitialCandidates);
        Assert.Same(definition.Settings.InitialCandidates, emptyItemsTurn.VisibleCandidates);
        Assert.Equal(SelectionRevision.Initial, emptyItemsTurn.Revision);
        Assert.Collection(
            textToSpeechPlayer.Calls,
            call =>
            {
                Assert.Equal("none", call.Text);
                Assert.Equal("de", call.LanguageCode);
            });
        captureClient.VerifyNoOtherCalls();
        recognitionClient.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_WhenInitialListeningTranscriptLaunchesSelection_SkipsAnnouncementAndCapture()
    {
        var captureClient = new Mock<ISpeechCaptureClient>(MockBehavior.Strict);
        var recognitionClient = new Mock<ISpeechRecognitionClient>(MockBehavior.Strict);
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();
        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                CreateSpeechTurnRunner(captureClient.Object, recognitionClient.Object, textToSpeechPlayer),
                ["prefetched", "zwei"],
                outcomes: CreateOutcomes(LaunchRecognizedCandidateAsync, CreateLaunch()),
                initialListeningTranscript: new SpeechTranscript("prefetched", ConfidencePercent: 98)));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:prefetched", result);
        Assert.Empty(textToSpeechPlayer.Calls);
        captureClient.VerifyNoOtherCalls();
        recognitionClient.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExecuteAsync_WhenInitialListeningTranscriptUnhandled_FallsBackToAnnouncementAndMicrophoneListening()
    {
        var capture = new SelectionDialogRuntimeTestCapture();
        var textToSpeechPlayer = new RecordingTextToSpeechPlayer();

        capture.SetupRecording();
        capture.SetupRecognition()
            .ReturnsAsync(new SpeechTranscript("eins", 98));

        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(
                capture.CreateTurnRunner(textToSpeechPlayer),
                ["eins", "zwei"],
                outcomes: CreateOutcomes(
                    onListeningInputAsync: (transcript, snapshot, _, _) =>
                    {
                        if (string.Equals(transcript, "repeat", StringComparison.Ordinal))
                        {
                            return Task.FromResult(
                                new SelectionDialogIntentStep<string>(
                                    SelectionDialogPhase.Listening,
                                    SelectionDialogCandidateTransition<string>.Preserve(),
                                    spokenPrompt: null));
                        }

                        return Task.FromResult(
                            CreateSelectionStep(SelectionDialogPhase.Launch, snapshot, transcript, spokenPrompt: null));
                    },
                    selectedLaunch: CreateLaunch()),
                initialListeningTranscript: new SpeechTranscript("repeat", ConfidencePercent: 98)));

        var result = await runtime.ExecuteAsync(CancellationToken.None);

        Assert.Equal("selected:eins", result);
        Assert.Collection(
            textToSpeechPlayer.Calls,
            call =>
            {
                Assert.Equal("announce", call.Text);
                Assert.Equal("de", call.LanguageCode);
            });
    }
}
