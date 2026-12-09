using System.Text.Json;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestContext;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestCoordinator;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestOutcomes;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.LexicalWakeListenerTestParameters;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(LexicalWakeListenerCoordinatorTests))]
public sealed class WakeDiagnosticsDeliveryTests
{
    [Fact]
    public async Task HeldDiagnosticResponse_AllowsMissFeedbackAndTheNextActivation()
    {
        const string participantSpeech = "participant private words";
        using var request = new HeldWakeDiagnosticsRequest();
        using var diagnostics = new RegisteredWakeDiagnosticsFixture(request);
        diagnostics.Mode.Activate(isDiagnostic: true);

        var input = new QueuedSpeechInputClient();
        await input.Queue.EnqueueRecordingAsync(CreatePcmAudio(1, 2));
        input.Queue.EnqueueTranscript(participantSpeech);
        await input.Queue.EnqueueRecordingAsync(CreatePcmAudio(1, 2));
        input.Queue.EnqueueTranscript("Okay Alex");

        var earcon = new RecordingEarconPlayer();
        var (context, _) = CreateContext(input, earconPlayer: earcon);
        var (sink, outcomes) = CreateRecordingOutcomeSink();
        var inventory = new WakeWordInventory(["Okay Alex"], ["Ok Alex"], notRecognizedEarconId: EarconId.FlowAck);

        using var wake = new CancellationTokenSource();
        var listener = CreateLoop().RunAsync(
            CreateWakeRuntimeContext(context, wakeMissDiagnosticsReporter: diagnostics.Reporter),
            sink, BuildParameters(inventory), wake.Token).AsTask();
        try
        {
            var body = await request.Body.WaitAsync(RegisteredWakeDiagnosticsFixture.Deadline);
            await listener.WaitAsync(RegisteredWakeDiagnosticsFixture.Deadline);

            Assert.True(request.IsPending);
            Assert.Equal(EarconId.FlowAck, Assert.Single(earcon.PlayedEarcons));
            Assert.Collection(outcomes,
                outcome => Assert.IsType<SpeechAssistantWakeWordMissedEvent>(outcome),
                outcome => Assert.IsType<SpeechAssistantWakeWordDetectedEvent>(outcome));

            using var json = JsonDocument.Parse(body);
            var report = json.RootElement;
            Assert.Equal("wake_miss_report", report.GetProperty("event").GetString());
            Assert.Equal(participantSpeech.Length, report.GetProperty("transcriptLength").GetInt32());
            Assert.Equal(3, report.GetProperty("tokenCount").GetInt32());
            Assert.Equal("wake-test-session", report.GetProperty("sessionId").GetString());
            Assert.Equal(diagnostics.Mode.ClientCorrelationId, report.GetProperty("clientCorrelationId").GetString());
            Assert.DoesNotContain(participantSpeech, body, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            request.Complete();
            wake.Cancel();
        }
    }
}
