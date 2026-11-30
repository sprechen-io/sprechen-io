using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.InputAcceptedCueTestData;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class WakeSetupInputAcceptedCueTests
{
    [Fact]
    public async Task WakeSetup_WhenSpeechCaptured_PlaysInputAcceptedCueOnce()
    {
        var indicator = CreateRecordingIndicatorSpy();
        var speechClient = new ScriptedSpeechInputClient();
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(Utterance()));
        speechClient.Script.EnqueueTranscript("ja");
        var worker = new SpeechRecognitionWorker(speechClient);
        var interactor = new WakeWordSetupSpeechInteractor(
            speechClient,
            worker,
            new RecordingTextToSpeechPlayer(),
            new NoOpEarconPlayer(),
            indicator.Object,
            NullLogger<WakeWordSetupSpeechInteractor>.Instance);

        var result = await interactor.PromptSpeechToTextAsync("Bitte sprechen", "de", CancellationToken.None);

        Assert.Equal("ja", result.Transcript);
        indicator.Verify(i => i.PlayInputAcceptedCueAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task WakeSetup_WhenNoSpeech_DoesNotPlayInputAcceptedCue()
    {
        var indicator = CreateRecordingIndicatorSpy();
        var speechClient = new ScriptedSpeechInputClient();
        await speechClient.Script.EnqueueRecordStepAsync(_ => throw new NoSpeechDetectedException());
        var worker = new SpeechRecognitionWorker(speechClient);
        var interactor = new WakeWordSetupSpeechInteractor(
            speechClient,
            worker,
            new RecordingTextToSpeechPlayer(),
            new NoOpEarconPlayer(),
            indicator.Object,
            NullLogger<WakeWordSetupSpeechInteractor>.Instance);

        var result = await interactor.PromptSpeechToTextAsync("Bitte sprechen", "de", CancellationToken.None);

        Assert.Null(result.Transcript);
        indicator.Verify(i => i.PlayInputAcceptedCueAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
