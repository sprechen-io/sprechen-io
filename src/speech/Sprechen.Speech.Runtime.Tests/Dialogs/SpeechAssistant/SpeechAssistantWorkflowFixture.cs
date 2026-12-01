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
    public ISpeechInteractionSignals? Signals { get; init; }

    public SpeechAssistantContext CreateContext<TSpeechClient>(TSpeechClient speechClient)
        where TSpeechClient : ISpeechInputClient, IModeAwareSpeechCaptureClient
    {
        return CreateContext(speechClient, speechClient, speechClient);
    }

    public SpeechAssistantContext CreateContextWithoutSpeechInput()
    {
        return CreateContext(Mock.Of<ISpeechInputClient>(), null, Mock.Of<ISpeechInputClient>());
    }

    public static SpeechAssistantContext CreateCatalogSelectionContext(
        ScriptedSpeechInputClient speechClient,
        SpeechAssistantWorkflowCatalog dialogs,
        ITextToSpeechPlayer? textToSpeech = null)
    {
        var fixture = new SpeechAssistantWorkflowFixture
        {
            TextToSpeech = textToSpeech,
            Catalog = dialogs.Catalog.Object,
            VoiceCommand = dialogs.VoiceCommand.Object
        };
        return fixture.CreateContext(speechClient);
    }

    public static async Task RunCatalogSelectionAsync(
        IDialogHost<SpeechAssistantEvent> host,
        SpeechAssistantContext context,
        SpeechAssistantWorkflowCatalog dialogs)
    {
        await host.StartAsync(CreateFlow(context), CancellationToken.None);

        await host.DispatchToActiveAsync(new SpeechAssistantLanguageSelectedEvent("de"), DispatchMode.Interrupt, CancellationToken.None);

        await dialogs.CatalogCalled.WaitAsync(TimeSpan.FromSeconds(2));
        await dialogs.VoiceCommandCalled.WaitAsync(TimeSpan.FromSeconds(2));
    }

    public static IDialogFlow<SpeechAssistantEvent> CreateFlow(
        SpeechAssistantContext context,
        SpeechAssistantState? initialState = null,
        Action<Exception>? onFaulted = null)
    {
        return DialogFlowFactory.CreateReducerFlow(
            initialState ?? SpeechAssistantState.Initial,
            new SpeechAssistantReducer(),
            context,
            onFaulted);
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
            Signals ?? new NoOpClientMessageBus().Signals,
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
