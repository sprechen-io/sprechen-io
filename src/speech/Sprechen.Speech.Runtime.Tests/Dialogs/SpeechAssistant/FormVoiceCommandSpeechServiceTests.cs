using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSpeechServiceFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandSpeechServiceTestCollection))]
public sealed class FormVoiceCommandSpeechServiceTests
{
    [Theory]
    [MemberData(nameof(SupportedLanguageIsoCodes))]
    public async Task ConfirmYesNoAsync_ParsesAffirmativeAndNegativeWords_ForEverySupportedLanguage(string isoCode)
    {
        Assert.Equal<bool?>(true, await ConfirmSingleSpokenAnswerAsync(isoCode, YesNo.GetYesWord(isoCode)));
        Assert.Equal<bool?>(false, await ConfirmSingleSpokenAnswerAsync(isoCode, YesNo.GetNoWord(isoCode)));
    }

    [Theory]
    [MemberData(nameof(SupportedLanguageIsoCodes))]
    public async Task ConfirmYesNoAsync_WhenAnswerUnrecognizedThenAffirmative_RePromptsWithinBudget_ForEverySupportedLanguage(string isoCode)
    {
        const string unparseableAnswer = "blubberdiblub";

        // Die erste Antwort wird ausdrücklich als nicht interpretierbar geprüft, damit kein zufälliger Ja/Nein-Treffer die erneute Nachfrage verdeckt.
        Assert.False(YesNo.TryParseYesNo(unparseableAnswer, isoCode, out _));

        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new ScriptedSpeechInputClient();
        var utterance = CreateUtterance();
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(utterance));
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(utterance));
        speechClient.Script.EnqueueTranscript(unparseableAnswer, 70);
        speechClient.Script.EnqueueTranscript(YesNo.GetYesWord(isoCode), 95);

        var textToSpeechPlayer = CreateCompletedPromptPlayer();

        var service = CreateScriptedService(messageBus, speechClient, textToSpeechPlayer.Object);

        var result = await service.ConfirmYesNoAsync(
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false, MaxRetries = 2, NoInputTimeoutMs = 500 }),
            "Confirm",
            isoCode,
            telemetryContext: null,
            CancellationToken.None);

        Assert.Equal<bool?>(true, result);

        textToSpeechPlayer.Verify(
            t => t.SpeakAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<double>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
        Assert.Equal(2, speechClient.RecordCallCount);
    }

    [Theory]
    [MemberData(nameof(SupportedLanguageIsoCodes))]
    public async Task ConfirmYesNoAsync_WhenBargeInEnabled_RecordsOnePromptInterruptionAttemptPerTurn_ForEverySupportedLanguage(string isoCode)
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new ScriptedSpeechInputClient();
        var utterance = CreateUtterance();
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(utterance));
        speechClient.Script.EnqueueTranscript(YesNo.GetYesWord(isoCode), 95);

        var textToSpeechPlayer = CreateCompletedPromptPlayer();

        var service = CreateScriptedService(messageBus, speechClient, textToSpeechPlayer.Object);

        var result = await service.ConfirmYesNoAsync(
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = true, MaxRetries = 2, NoInputTimeoutMs = 500 }),
            "Confirm",
            isoCode,
            telemetryContext: null,
            CancellationToken.None);

        // Auch bei erlaubtem Dazwischensprechen verwendet die Bestätigung genau einen Versuch im Modus PromptInterruption.
        Assert.Equal<bool?>(true, result);
        Assert.Equal(1, speechClient.RecordCallCount);
        Assert.Equal([SpeechCaptureMode.PromptInterruption], speechClient.RecordModes);
    }

    [Fact]
    public async Task ConfirmYesNoAsync_WhenBargeInDisabled_RecordsShortConfirmationModeNotListening()
    {
        // Bestätigungen ohne Dazwischensprechen verwenden ShortConfirmation statt des strengeren Listening-Modus.
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new ScriptedSpeechInputClient();
        var utterance = CreateUtterance();
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(utterance));
        speechClient.Script.EnqueueTranscript(YesNo.GetYesWord("de"), 95);

        var textToSpeechPlayer = CreateCompletedPromptPlayer();

        var service = CreateScriptedService(messageBus, speechClient, textToSpeechPlayer.Object);

        var result = await service.ConfirmYesNoAsync(
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false, MaxRetries = 2, NoInputTimeoutMs = 500 }),
            "Confirm",
            "de",
            telemetryContext: null,
            CancellationToken.None);

        Assert.Equal<bool?>(true, result);
        Assert.Equal([SpeechCaptureMode.ShortConfirmation], speechClient.RecordModes);
    }

    [Fact]
    public async Task CaptureConfirmationTranscriptAsync_RecordsShortConfirmationMode_NotListening()
    {
        // Die Antwort übernehmen bleibt bei der Wertbestätigung erhalten; geprüft wird der Modus ShortConfirmation, keine akustische Erkennung.
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new ScriptedSpeechInputClient();
        var utterance = CreateUtterance();
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(utterance));
        speechClient.Script.EnqueueTranscript("übernehmen", 95);

        var textToSpeechPlayer = CreateCompletedPromptPlayer();

        var service = CreateScriptedService(messageBus, speechClient, textToSpeechPlayer.Object);

        var result = await service.CaptureConfirmationTranscriptAsync(
            "Name ist Max. Zum Übernehmen sagen Sie übernehmen.",
            "de",
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false, MaxRetries = 2, NoInputTimeoutMs = 500 }),
            onStartListening: static () => { },
            telemetryContext: null,
            keyterms: null,
            CancellationToken.None);

        Assert.Equal("übernehmen", result.Transcript);
        Assert.Equal([SpeechCaptureMode.ShortConfirmation], speechClient.RecordModes);
    }

    public static TheoryData<string> SupportedLanguageIsoCodes()
    {
        var data = new TheoryData<string>();
        foreach (var isoCode in VoiceInterfaceModelCatalog.SupportedLanguages)
        {
            data.Add(isoCode);
        }

        return data;
    }

    private static async Task<bool?> ConfirmSingleSpokenAnswerAsync(string isoCode, string spokenAnswer)
    {
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new ScriptedSpeechInputClient();
        var utterance = CreateUtterance();
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(utterance));
        speechClient.Script.EnqueueTranscript(spokenAnswer, 95);

        var textToSpeechPlayer = CreateCompletedPromptPlayer();

        var service = CreateScriptedService(messageBus, speechClient, textToSpeechPlayer.Object);

        return await service.ConfirmYesNoAsync(
            CreateCaptureSettings(new VoiceDialogSettings { AllowBargeIn = false, MaxRetries = 2, NoInputTimeoutMs = 500 }),
            "Confirm",
            isoCode,
            telemetryContext: null,
            CancellationToken.None);
    }
}
