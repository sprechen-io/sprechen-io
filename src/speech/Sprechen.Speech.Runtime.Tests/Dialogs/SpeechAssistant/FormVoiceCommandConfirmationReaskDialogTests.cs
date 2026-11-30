using Moq;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft die Bestätigungsnachfrage über den echten Sprachdienst mit Aufnahme-
/// und Sprachausgabedoubles. Nach simulierter Stille soll genau eine Nachfrage
/// mit dem Wert folgen; die anschließende Antwort nimmt ihn an. Eine Meldung
/// über nicht verstandene Eingabe darf dabei nicht ausgegeben werden.
/// </summary>
public sealed class FormVoiceCommandConfirmationReaskDialogTests
{
    [Fact]
    public async Task SilenceAtTheGate_SpeaksOneTrueReask_ThenAcceptsTheValue()
    {
        var spoken = new List<string>();
        var speechClient = new ScriptedSpeechInputClient();
        // Erste Antwort: Stille (kein Sprachbeginn im Fenster); zweite Antwort: das Annahmewort.
        await speechClient.Script.EnqueueRecordStepAsync(_ => throw new NoSpeechDetectedException());
        await speechClient.Script.EnqueueRecordStepAsync(
            _ => Task.FromResult(new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, [Array.Empty<byte>()])));
        speechClient.Script.EnqueueTranscript("übernehmen", confidencePercent: 99);

        await using var recognitionWorker = new SpeechRecognitionWorker(speechClient);
        var speechService = FormVoiceCommandSpeechServiceTestFactory.CreateWithScriptedInput(
            speechClient,
            recognitionWorker,
            new RecordingTextToSpeechPlayer(spoken.Add));

        var contract = FormVoiceCommandConfirmationReaskDialogModel.CreateContract();
        var context = FormVoiceCommandConfirmationReaskDialogModel.CreateContext(contract);
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var handler = CreateHandler(speechService, telemetry.Object);
        var turnContext = await FormVoiceCommandConfirmationReaskDialogTurn.CreateAsync(contract, context, telemetry.Object);

        var result = await handler.HandleAsync(
            turnContext,
            new FormVoiceCommandConfirmationRequest("max"),
            CancellationToken.None);

        Assert.True(result.ShouldContinue);
        var prompts = spoken.Where(line => line.StartsWith("tts:de:", StringComparison.Ordinal)).Select(line => line["tts:de:".Length..]).ToList();
        var firstQuestion = prompts.FindIndex(p => p.Contains("Name ist", StringComparison.Ordinal) && p.Contains("übernehmen", StringComparison.Ordinal));
        var reask = prompts.FindIndex(p => p.StartsWith("Ich habe nichts gehört.", StringComparison.Ordinal));
        Assert.True(firstQuestion >= 0, string.Join(" | ", prompts));
        Assert.True(reask > firstQuestion, string.Join(" | ", prompts));
        Assert.Contains("Name ist max. Übernehmen oder ändern?", prompts[reask], StringComparison.Ordinal);
        Assert.Equal(1, prompts.Count(p => p.StartsWith("Ich habe nichts gehört.", StringComparison.Ordinal)));
        Assert.DoesNotContain(prompts, p => p.Contains("nicht verstanden", StringComparison.Ordinal));
        Assert.Equal(2, speechClient.RecordCallCount);
    }

    private static FormVoiceCommandConfirmationHandler CreateHandler(
        IFormVoiceCommandSpeechService speechService,
        IEvaluationTelemetry telemetry)
    {
        var renderer = FormFieldAccumulationTestFactory.CreateRenderer();
        var parser = FormFieldAccumulationTestFactory.CreateParser();
        var commandExecutionService = new FormVoiceCommandGlobalCommandExecutionService(
            telemetry,
            new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict).Object);
        return new FormVoiceCommandConfirmationHandler(
            new FormVoiceCommandConfirmationValuePresenter(speechService, renderer),
            FormVoiceCommandFieldConfirmationTestFactory.CreateDecisionService(speechService, parser),
            new FormVoiceCommandConfirmationRepairActionFlow(telemetry, speechService, commandExecutionService),
            new FormVoiceCommandConfirmedFieldCompletionFlow(
                speechService,
                Mock.Of<IEarconPlayer>(),
                new FormClosingReviewTurnFlow(speechService, commandExecutionService)),
            new FormVoiceCommandFieldErrorHandlingService(telemetry, speechService, new FormVoiceCommandSpokenOutputReplayBuffer(), new CaptureReplayPolicy()));
    }
}
