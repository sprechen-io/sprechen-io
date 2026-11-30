using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestContext;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestCoordinator;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestOutcomes;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestParameters;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(LexicalWakeListenerCoordinatorTests))]
public sealed class LexicalWakeListenerDiagnosticsTests
{
    // Ein leeres Erkennungsergebnis belegt keine Stille der Person. Der Test lässt
    // die Schleife bis zum Abbruch weiterlaufen und prüft diese Unterscheidung in der Diagnose.
    [Fact]
    public async Task RunAsync_WhenTranscriptionIsEmpty_RecordsAnEmptyResult_NotSilence()
    {
        var speechClient = new QueuedSpeechInputClient();
        await speechClient.Queue.EnqueueRecordingAsync(CreatePcmAudio(1, 2));
        speechClient.Queue.EnqueueTranscript(string.Empty);

        var (context, trace) = CreateContext(speechClient);
        var outcomeSink = CreateRecordingOutcomeSink([]);
        var loop = CreateLoop();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        try
        {
            await loop.RunAsync(
                CreateWakeRuntimeContext(context),
                outcomeSink,
                BuildParameters(new WakeWordInventory(["Okay"], [])),
                cts.Token);
        }
        catch (OperationCanceledException)
        {
        }

        Assert.Contains(
            trace.Entries,
            entry => entry.Message.Contains("returned an empty result", StringComparison.Ordinal));
        Assert.DoesNotContain(
            trace.Entries,
            entry => entry.Message.Contains("returned no speech", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RunAsync_WhenTheWakeWordDoesNotMatch_ReportsAggregatesWithoutTracingParticipantSpeech()
    {
        const string participantSpeech = "DE89 3704 0044 0532 0130 00";
        // Der fehlgeschlagene Aktivierungsversuch wird mit Längen und Status gemeldet,
        // ohne seinen Transkripttext in Diagnosemeldungen aufzunehmen. Die folgende Aktivierung erzeugt keinen weiteren Fehlbericht.
        var speechClient = new QueuedSpeechInputClient();
        await speechClient.Queue.EnqueueRecordingAsync(CreatePcmAudio(1, 2));
        speechClient.Queue.EnqueueTranscript(participantSpeech);
        await speechClient.Queue.EnqueueRecordingAsync(CreatePcmAudio(1, 2));
        speechClient.Queue.EnqueueTranscript("Okay Alex");

        var reporter = new RecordingWakeMissDiagnosticsReporter();
        var inventory = new WakeWordInventory(["Okay Alex", "Hey Alex"], ["Ok Alex"]);
        var (context, trace) = CreateContext(speechClient);
        var outcomeSink = CreateRecordingOutcomeSink([]);
        var loop = CreateLoop();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await loop.RunAsync(
            CreateWakeRuntimeContext(context, wakeMissDiagnosticsReporter: reporter),
            outcomeSink,
            BuildParameters(inventory),
            cts.Token);

        var report = Assert.Single(reporter.Reports);
        Assert.Equal(participantSpeech.Length, report.TranscriptLength);
        Assert.Equal("de89 3704 0044 0532 0130 00".Length, report.NormalizedTranscriptLength);
        Assert.Equal(6, report.TokenCount);
        Assert.Contains("okay alex", report.ActivationForms, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("ok alex", report.RecognitionOnlyActivationForms, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            trace.Entries,
            entry => entry.Message.Contains(participantSpeech, StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(
            trace.Entries,
            entry => entry.Message.Contains("de89 3704 0044 0532 0130 00", StringComparison.OrdinalIgnoreCase));
    }
}
