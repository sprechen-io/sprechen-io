using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Proto;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal sealed class SpeechAssistantWorkflowFixture
{
    public UserLanguageState? LanguageState { get; init; }
    public IUserLanguageSettingsWorkflow? LanguageSettings { get; init; }
    public ITextToSpeechPlayer? TextToSpeech { get; init; }
    public IFormsCatalogDialog? Catalog { get; init; }
    public IVoiceCommandDialog? VoiceCommand { get; init; }

    public SpeechAssistantContext CreateContext<TSpeechClient>(TSpeechClient speechClient)
        where TSpeechClient : ISpeechInputClient, IModeAwareSpeechCaptureClient
    {
        return CreateContext(speechClient, speechClient, speechClient);
    }

    public SpeechAssistantContext CreateContextWithoutSpeechInput()
    {
        return CreateContext(Mock.Of<ISpeechInputClient>(), null, Mock.Of<ISpeechInputClient>());
    }

    public static IDialogFlow<SpeechAssistantEvent> CreateFlow(
        SpeechAssistantContext context,
        SpeechAssistantState? initialState = null)
    {
        return DialogFlowFactory.CreateReducerFlow(
            initialState ?? SpeechAssistantState.Initial,
            new SpeechAssistantReducer(),
            context);
    }

    public static async Task EnqueueUtteranceAsync(ScriptedSpeechInputClient speechClient, string transcript)
    {
        await speechClient.Script.EnqueueRecordStepAsync(_ => Task.FromResult(CreateUtterance()));
        speechClient.Script.EnqueueTranscript(transcript);
    }

    public static CapturedSpeechAudio CreateUtterance()
    {
        return new CapturedSpeechAudio(SpeechAudioMimeType.Pcm, new[] { new byte[] { 1, 2, 3 } });
    }

    private SpeechAssistantContext CreateContext(
        ISpeechCaptureClient captureClient,
        IModeAwareSpeechCaptureClient? modeAwareCaptureClient,
        ISpeechRecognitionClient recognitionClient)
    {
        return SpeechAssistantContextTestFactory.Create(
            new NoOpClientMessageBus().Signals,
            SpeechAssistantContextTestFactory.CreateSetup(
                LanguageState ?? new UserLanguageState(),
                LanguageSettings ?? Mock.Of<IUserLanguageSettingsWorkflow>()),
            new(captureClient, modeAwareCaptureClient, recognitionClient),
            new(
                TextToSpeech ?? new NoOpTextToSpeechPlayer(),
                new NoOpEarconPlayer()),
            SpeechAssistantContextTestFactory.CreateWakeDetection(new FixedWakeWordProvider(["Okay"])),
            SpeechAssistantContextTestFactory.CreateDialogs(
                Catalog ?? new NoOpFormsCatalogDialog(),
                new NoOpFormSelectionDialog(),
                VoiceCommand ?? new NoOpVoiceCommandDialog()),
            new(NullLogger<SpeechAssistantService>.Instance));
    }
}
