using System.Linq.Expressions;
using Moq;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using AppSpeechTranscript = Sprechen.Speech.App.Contracts.Services.SpeechTranscript;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class WakeWordSetupWorkflowTests
{
    private static readonly Expression<Func<ISpeechInputClient, Task<AppSpeechTranscript>>> Transcribe =
        client => client.SpeechToTextAsync(
            It.IsAny<CapturedSpeechAudio>(),
            It.IsAny<string?>(),
            It.IsAny<RecognitionProfile>(),
            It.IsAny<CancellationToken>(),
            It.IsAny<SpeechKeyterms?>());

    [Fact]
    public async Task WhenModeledWakeWordsAreAvailable_UsesModelFallbackAndDoesNotPersistOnDecline()
    {
        var utteranceClient = CreateDecliningClient(MockBehavior.Strict);

        var (voiceSettings, tts) = await RunSetupAsync(utteranceClient.Object, MockBehavior.Strict);

        voiceSettings.Verify(
            settings => settings.SetWakeWordActivationFormsOverrideAsync(It.IsAny<string[]>(), It.IsAny<CancellationToken>()),
            Times.Never);
        utteranceClient.Verify(client => client.RecordAsync(It.IsAny<CancellationToken>()), Times.Once);
        tts.Verify(player => player.SpeakAsync(It.IsAny<string>(), "en", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task WhenWakeWordCaptureFails_ReAsksInsteadOfSayingItDidNotUnderstand()
    {
        // Scheitert die Erkennung, soll die Frage erneut kommen, ohne der Person Unverständlichkeit zuzuschreiben.
        var yesNoAnswered = false;
        var utteranceClient = CreateRecordingClient(MockBehavior.Strict);
        utteranceClient
            .Setup(Transcribe)
            .Returns(() =>
            {
                // Nach der Zustimmung scheitern alle Erkennungsversuche an der vollen Warteschlange.
                if (!yesNoAnswered)
                {
                    yesNoAnswered = true;
                    return Task.FromResult(new AppSpeechTranscript("yes", null));
                }

                throw new SpeechRecognitionQueueFullException(queueDepth: 8);
            });

        var spokenTexts = new List<string>();
        var (voiceSettings, _) = await RunSetupAsync(utteranceClient.Object, MockBehavior.Strict, spokenTexts.Add);

        // Nach der ersten Ausgabe folgen genau drei gleiche Ausgaben, ohne zusätzliche Fehlermeldung.
        Assert.Equal(4, spokenTexts.Count);
        var afterTheChangeQuestion = spokenTexts.Skip(1).ToArray();
        Assert.Equal(3, afterTheChangeQuestion.Length);
        Assert.Single(afterTheChangeQuestion.Distinct(StringComparer.Ordinal));
        voiceSettings.Verify(
            settings => settings.SetWakeWordActivationFormsOverrideAsync(It.IsAny<string[]>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task WhenUserDoesNotRespondToYesNoPrompt_TreatsAsDecline()
    {
        var utteranceClient = new Mock<ISpeechInputClient>(MockBehavior.Strict);
        utteranceClient
            .Setup(client => client.RecordAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NoSpeechDetectedException());

        var (voiceSettings, _) = await RunSetupAsync(utteranceClient.Object, MockBehavior.Strict);

        utteranceClient.Verify(client => client.RecordAsync(It.IsAny<CancellationToken>()), Times.Exactly(3));
        voiceSettings.Verify(
            settings => settings.SetWakeWordActivationFormsOverrideAsync(It.IsAny<string[]>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task WhenUserProvidesNoWakeWords_DoesNotPersistOverride()
    {
        var utteranceClient = CreateScriptedClient(MockBehavior.Strict, "yes", " ", " ", " ");

        var (voiceSettings, _) = await RunSetupAsync(utteranceClient.Object, MockBehavior.Strict);

        voiceSettings.Verify(
            settings => settings.SetWakeWordActivationFormsOverrideAsync(It.IsAny<string[]>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task WhenUserDeclinesChange_DoesNotPersistOverride()
    {
        var utteranceClient = CreateDecliningClient(MockBehavior.Loose);

        var (voiceSettings, _) = await RunSetupAsync(utteranceClient.Object, MockBehavior.Loose);

        voiceSettings.Verify(
            settings => settings.SetWakeWordActivationFormsOverrideAsync(It.IsAny<string[]>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task WhenUserChangesWakeWordsAndConfirms_PersistsOverride()
    {
        var voiceSettings = await RunEnrollmentAsync("alpha, beta");

        voiceSettings.Verify(
            settings => settings.SetWakeWordActivationFormsOverrideAsync(
                It.Is<string[]>(wakeWords => wakeWords.SequenceEqual(new[] { "alpha", "beta" }, StringComparer.OrdinalIgnoreCase)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task WhenUserIncludesOkayPrefixInWakeWords_PersistsFullActivationForms()
    {
        var voiceSettings = await RunEnrollmentAsync("Okay alpha, beta");

        voiceSettings.Verify(
            settings => settings.SetWakeWordActivationFormsOverrideAsync(
                It.Is<string[]>(wakeWords => wakeWords.SequenceEqual(new[] { "Okay alpha", "beta" }, StringComparer.OrdinalIgnoreCase)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static async Task<Mock<IVoiceActivationSettings>> RunEnrollmentAsync(string wakeWordsTranscript)
    {
        var utteranceClient = CreateScriptedClient(MockBehavior.Loose, "yes", wakeWordsTranscript, "yes");

        var (voiceSettings, _) = await RunSetupAsync(utteranceClient.Object, MockBehavior.Loose);
        return voiceSettings;
    }

    private static Mock<ISpeechInputClient> CreateDecliningClient(MockBehavior behavior)
    {
        var utteranceClient = CreateRecordingClient(behavior);
        utteranceClient.Setup(Transcribe).ReturnsAsync(new AppSpeechTranscript("no", null));
        return utteranceClient;
    }

    private static Mock<ISpeechInputClient> CreateRecordingClient(MockBehavior behavior)
    {
        var utteranceClient = new Mock<ISpeechInputClient>(behavior);
        utteranceClient
            .Setup(client => client.RecordAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateUtterance());
        return utteranceClient;
    }

    private static Mock<ISpeechInputClient> CreateScriptedClient(MockBehavior behavior, params string[] transcripts)
    {
        var utteranceClient = new Mock<ISpeechInputClient>(behavior);
        var recordings = utteranceClient.SetupSequence(client => client.RecordAsync(It.IsAny<CancellationToken>()));
        var recognition = utteranceClient.SetupSequence(Transcribe);
        foreach (var transcript in transcripts)
        {
            recordings.ReturnsAsync(CreateUtterance());
            recognition.ReturnsAsync(new AppSpeechTranscript(transcript, null));
        }

        return utteranceClient;
    }

    private static async Task<(Mock<IVoiceActivationSettings> VoiceSettings, Mock<ITextToSpeechPlayer> Tts)> RunSetupAsync(
        ISpeechInputClient utteranceClient,
        MockBehavior behavior,
        Action<string>? onSpeak = null)
    {
        var voiceSettings = new Mock<IVoiceActivationSettings>(behavior);
        voiceSettings
            .Setup(settings => settings.GetWakeWordActivationFormsOverrideAsync(It.IsAny<CancellationToken>()))
            .Returns(new ValueTask<string[]>(Array.Empty<string>()));

        var tts = new Mock<ITextToSpeechPlayer>(behavior);
        var speak = tts.Setup(player => player.SpeakAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()));
        if (onSpeak is not null)
        {
            speak.Callback<string, string, CancellationToken>((text, _, _) => onSpeak(text));
        }

        speak.Returns(Task.CompletedTask);

        var (earconPlayer, messageBus) = CreateRecordingMocks(behavior);
        var workflow = WakeWordSetupWorkflowTestFactory.Create(
            voiceSettings.Object,
            utteranceClient,
            tts.Object,
            earconPlayer,
            SpeechInteractionSignalsTestFactory.Create(messageBus));

        await workflow.EnsureWakeWordsConfiguredAsync("en", CancellationToken.None);
        return (voiceSettings, tts);
    }

    private static (IEarconPlayer EarconPlayer, IClientMessageBus MessageBus) CreateRecordingMocks(MockBehavior behavior)
    {
        if (behavior == MockBehavior.Loose)
        {
            return (Mock.Of<IEarconPlayer>(), Mock.Of<IClientMessageBus>());
        }

        var earconPlayer = new Mock<IEarconPlayer>(behavior);
        earconPlayer.Setup(player => player.PlayAsync(It.IsAny<EarconId>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        earconPlayer.Setup(player => player.StopAllAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);

        var messageBus = new Mock<IClientMessageBus>(behavior);
        messageBus.Setup(bus => bus.PublishAsync(It.IsAny<SpeechAssistantRecordingStateChanged>()))
            .Returns(ValueTask.CompletedTask);

        return (earconPlayer.Object, messageBus.Object);
    }

    private static CapturedSpeechAudio CreateUtterance()
    {
        return new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, new[] { new byte[] { 0x00, 0x00 } });
    }
}
