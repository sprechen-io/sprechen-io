using System.Collections.Immutable;
using Moq;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryExpectations;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandNavigationTestData;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogCarryoverTests
{
    [Fact]
    public async Task ExecuteAsync_WhenSharedVariablesConfigured_CarriesValuesFromPrerequisiteForm_AndAnnounces()
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();

        var catalog = CreateSharedVariablesCatalog();
        var mdaCatalog = new FixedFormsCatalogDataClient(catalog);
        var mdaFormContracts = new MapMdaFormContractDataClient([CreateSharedVariablesTargetContract()]);
        var applicationSession = new SpeechAssistantApplicationSessionState(
            ImmutableDictionary.Create<string, SpeechAssistantFormSessionState>(StringComparer.OrdinalIgnoreCase)
                .Add(
                    "part1",
                    new SpeechAssistantFormSessionState(
                        ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase).Add("email", "max@example.com"),
                        IsSubmitted: true)));

        var evaluationSession = new EvaluationSession("shared-session", EvaluationChannel.Voice, "sample.multi", "form-1");
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        telemetry
            .Setup(t => t.StartSessionAsync("sample.multi", "part2", "de", EvaluationChannel.Voice, It.IsAny<CancellationToken>()))
            .ReturnsAsync(evaluationSession);
        ConfigureSubmittedSessionTelemetry(telemetry, evaluationSession);
        ConfigureFieldAndCommandTelemetry(telemetry, evaluationSession);
        ConfigureRepairTelemetry(telemetry, evaluationSession);
        telemetry
            .Setup(t => t.TrackAmbiguityResolved(
                evaluationSession,
                It.IsAny<string>(),
                It.IsAny<string>(),
                CommandSignalClass.Clear,
                It.IsAny<string>(),
                It.IsAny<string>(),
                GlobalCommandIds.Next));

        await EnqueueUtterancesAsync(speechClient, 2);
        speechClient.Queue.EnqueueTranscript("befehl weiter");
        speechClient.Queue.EnqueueTranscript("absenden");

        var dialog = CreateDialog(
            messageBus.Signals,
            speechClient,
            tts,
            mdaCatalog,
            mdaFormContracts,
            telemetry.Object);

        var result = await dialog.ExecuteAsync(
            "de",
            "sample.multi",
            formId: "part2",
            applicationSession,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.True(result.WasSubmitted);
        Assert.Equal("max@example.com", result.ValuesByVariableId["email"]);

        var calls = tts.Calls.ToArray();
        Assert.StartsWith("Formular ", calls[1].Text);
        calls = calls.Where((call, index) => index != 1).ToArray();
        Assert.Equal(4, calls.Length);
        Assert.Equal("Ein Hinweis vorab. Ich habe E-Mail aus dem Formular Teil 1 \u00fcbernommen.", calls[0].Text);
        Assert.Equal("Feldgruppe Main.", calls[1].Text);
        Assert.Equal("Feld 1 von 1 heißt E-Mail. Oder sagen Sie buchstabieren.", calls[2].Text);
        Assert.Equal("Das Formular wurde abgesendet.", calls[3].Text);

        telemetry.Verify(t => t.EndSessionAsync(evaluationSession, EvaluationOutcome.Submitted, It.IsAny<EvaluationTaskCompletion>(), It.IsAny<CancellationToken>()), Times.Once);
        telemetry.Verify(t => t.TrackGlobalCommand(evaluationSession, "next"), Times.Once);
    }
}
