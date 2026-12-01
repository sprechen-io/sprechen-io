using Sprechen.Speech.State;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.WakeWordEffectScenario;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(ListenForWakeWordEffectTests))]
public sealed class ListenForWakeWordEffectTests
{
    [Fact]
    public async Task ExecuteAsync_WhenTranscriptContainsWakeWord_DispatchesWakeWordDetected()
    {
        var speechClient = await QueueWakeWordAsync();

        var trace = new RecordingSpeechAssistantTrace();

        var context = new WakeWordEffectScenario(speechClient).CreateContext(speechAssistantTrace: trace);

        var dispatch = new RecordedWakeDispatch();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        await dispatch.ExecuteAsync(context, cts.Token);

        var wakeEvent = Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(dispatch.Event);
        Assert.Equal("Okay", wakeEvent.Transcript);
        Assert.False(wakeEvent.HasCommandText);
        Assert.Equal(string.Empty, wakeEvent.CommandText);
        Assert.NotEmpty(wakeEvent.CorrelationId);
        Assert.Equal(DispatchMode.Interrupt, dispatch.Mode);
        Assert.Contains(
            trace.Entries,
            entry => entry.Scope == SpeechAssistantTraceScope.WakeWordEffect
                && entry.CorrelationId == wakeEvent.CorrelationId
                && entry.Message == "Wake word detected without inline command.");
        Assert.Contains(
            trace.Entries,
            entry => entry.Scope == SpeechAssistantTraceScope.PostWakeWordRecovery
                && entry.CorrelationId == wakeEvent.CorrelationId
                && entry.Message.Contains("wake activation")
                && entry.Message.Contains("commandTextPresent=False")
                && entry.Message.Contains("transcriptLen=4"));
    }

    [Fact]
    public async Task ExecuteAsync_WhenModeAwareCaptureClientIsAvailable_UsesActivationListeningMode()
    {
        var speechClient = await ScriptWakeWordAsync("Okay Alpha", confidencePercent: 90);

        var context = new WakeWordEffectScenario(speechClient).CreateContext();

        var dispatch = new RecordedWakeDispatch();

        await dispatch.ExecuteAsync(context, CancellationToken.None);

        var wakeEvent = Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(dispatch.Event);
        Assert.Equal("Okay Alpha", wakeEvent.Transcript);
        Assert.True(wakeEvent.HasCommandText);
        Assert.Equal("alpha", wakeEvent.CommandText);
        Assert.Single(speechClient.RecordModes);
        Assert.Equal(SpeechCaptureMode.ActivationListening, speechClient.RecordModes[0]);
    }

    [Fact]
    public async Task ExecuteAsync_WhenLexicalWakeWordDetected_DoesNotCarryPostWakeCaptureCursor()
    {
        var speechClient = await ScriptWakeWordAsync("Okay");

        var sampleRing = new InMemorySpeechSampleRing(maxLookbackMs: 5_000);
        sampleRing.WriteSamples(new byte[2048]);
        var context = new WakeWordEffectScenario(speechClient).CreateContext(sampleRing: sampleRing);

        var dispatch = new RecordedWakeDispatch();

        await dispatch.ExecuteAsync(context, CancellationToken.None);

        var wakeEvent = Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(dispatch.Event);
        Assert.Equal(0L, wakeEvent.Cursor.SampleIndex);
    }

    [Fact]
    public async Task ExecuteAsync_WhenWakeWordAppearsAfterNoise_DispatchesWakeWordDetected()
    {
        var speechClient = new QueuedSpeechInputClient();
        await speechClient.Queue.EnqueueRecordingAsync(
            new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, new[] { new byte[] { 1 } }));
        await speechClient.Queue.EnqueueRecordingAsync(
            new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, new[] { new byte[] { 2 } }));

        speechClient.Queue.EnqueueTranscript("ja");
        speechClient.Queue.EnqueueTranscript("Okay");

        var context = new WakeWordEffectScenario(speechClient).CreateContext();

        var dispatch = new RecordedWakeDispatch();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        await dispatch.ExecuteAsync(context, cts.Token);

        var wakeEvent = Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(dispatch.Event);
        Assert.Equal("Okay", wakeEvent.Transcript);
        Assert.False(wakeEvent.HasCommandText);
        Assert.Equal(2, speechClient.RecordCallCount);
    }

    private static async Task<ScriptedSpeechInputClient> ScriptWakeWordAsync(
        string transcript,
        int? confidencePercent = null)
    {
        var speechClient = new ScriptedSpeechInputClient();
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(
            new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, [new byte[] { 1, 2 }])));
        speechClient.Script.EnqueueTranscript(transcript, confidencePercent);
        return speechClient;
    }
}

[CollectionDefinition(nameof(ListenForWakeWordEffectTests))]
public sealed class ListenForWakeWordEffectTestCollection
{
}
