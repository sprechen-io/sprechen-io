using Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal sealed class SpeechAssistantWakeSessionSetup
{
    internal static readonly TimeSpan EndToEndTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan SimulatedUserResponseDelay = TimeSpan.FromMilliseconds(50);

    private readonly SpeechAssistantEndToEndFixture fixture;
    private readonly RecordingLogger<ClientMessageBus> messageBusLogger;
    private readonly RecordingLogger<SpeechAssistantService> assistantLogger;
    private readonly IEarconPlayer earconPlayer;

    internal SpeechAssistantWakeSessionSetup(SpeechAssistantEndToEndFixture fixture, bool recordFeedback = false)
    {
        this.fixture = fixture;
        messageBusLogger = new RecordingLogger<ClientMessageBus>();
        var messageBus = new ClientMessageBus(messageBusLogger);
        InteractionSignals = new ClientMessageBusSpeechInteractionSignals(messageBus);
        assistantLogger = new RecordingLogger<SpeechAssistantService>();
        VoiceSettings = new InMemoryVoiceActivationSettings();
        SpeechInputClient = new QueuedSpeechInputClient(SimulatedUserResponseDelay);
        if (recordFeedback)
        {
            (TextToSpeechPlayer, earconPlayer, ReadFeedback) = fixture.CreateFeedbackRecorders();
        }
        else
        {
            TextToSpeechPlayer = new RecordingTextToSpeechPlayer();
            earconPlayer = new NoOpEarconPlayer();
        }

        UserLanguageState = new UserLanguageState();
        UserLanguageState.SetSelectedIsoCode("de");
    }

    internal ISpeechInteractionSignals InteractionSignals { get; }
    internal InMemoryVoiceActivationSettings VoiceSettings { get; }
    internal QueuedSpeechInputClient SpeechInputClient { get; }
    internal RecordingTextToSpeechPlayer TextToSpeechPlayer { get; }
    internal Func<IReadOnlyList<string>>? ReadFeedback { get; }
    internal UserLanguageState UserLanguageState { get; }

    internal async Task EnqueueSpeechAsync(
        int recordingCount,
        params (string Text, int? ConfidencePercent)[] transcripts)
    {
        // Die Zustimmung zur Sprache wird vor den Eingaben für den Aktivierungsdialog eingereiht.
        await fixture.EnqueueKeptSessionEntryLanguageAsync(SpeechInputClient, UserLanguageState);
        await fixture.EnqueueUtterancesAsync(SpeechInputClient, recordingCount, transcripts);
    }

    internal SpeechAssistantService CreateAssistant(IWakeWordProvider wakeWordProvider, IFormsCatalogDialog? catalogDialog = null)
    {
        var assistantContext = SpeechAssistantContextTestFactory.Create(
            InteractionSignals,
            SpeechAssistantContextTestFactory.CreateSetup(UserLanguageState),
            new(SpeechInputClient),
            new(TextToSpeechPlayer, earconPlayer),
            wakeWordProvider,
            SpeechAssistantContextTestFactory.CreateDialogs(
                catalogDialog ?? new FixedFormsCatalogDialog("test-app", "Test Application"),
                new FixedFormSelectionDialog("main-form"),
                new EchoVoiceCommandDialog(SpeechInputClient, TextToSpeechPlayer)),
            assistantLogger);

        return new SpeechAssistantService(assistantContext);
    }

    internal async Task StartAndWaitForLanguageAsync(SpeechAssistantService assistant)
    {
        await assistant.StartAsync(CancellationToken.None);

        try
        {
            await fixture.WaitUntilAsync(
                () => string.Equals(UserLanguageState.SelectedIsoCode, "de", StringComparison.Ordinal),
                EndToEndTimeout);
        }
        catch (TimeoutException ex)
        {
            throw fixture.CreateLanguageSelectionTimeout(
                assistant,
                UserLanguageState,
                SpeechInputClient,
                TextToSpeechPlayer,
                messageBusLogger,
                assistantLogger,
                ex);
        }
    }

    internal async Task WaitForSpokenAsync(string text, string? timeoutMessage = null)
    {
        try
        {
            await fixture.WaitUntilAsync(
                () => TextToSpeechPlayer.Calls.Any(call => call.Text == text && call.LanguageCode == "de"),
                EndToEndTimeout);
        }
        catch (TimeoutException ex) when (timeoutMessage is not null)
        {
            throw new TimeoutException($"{timeoutMessage} TTS calls: {DescribeSpokenCalls()}", ex);
        }
    }

    internal async Task<TimeoutException> CreateWakeOverrideTimeoutAsync(TimeoutException inner)
    {
        var dump = DescribeSpokenCalls();
        var wakeWords = string.Join(
            ",",
            await VoiceSettings.GetWakeWordActivationFormsOverrideAsync(CancellationToken.None));

        var sttDump = string.Join(
            " | ",
            SpeechInputClient.SpeechToTextCalls.Select(call => $"{call.LanguageCode}:{call.Text}"));

        var busDump = string.Join(
            " | ",
            messageBusLogger.Entries.Select(entry => $"{entry.Level}:{entry.Message}:{entry.Exception?.Message}"));

        return new TimeoutException(
            $"Voice command did not complete in time. selectedIso={UserLanguageState.SelectedIsoCode ?? "<null>"}, recordCalls={SpeechInputClient.RecordCallCount}, wakeOverride={wakeWords}, TTS calls: {dump}, STT calls: {sttDump}, busLogs: {busDump}",
            inner);
    }

    private string DescribeSpokenCalls()
        => string.Join(" | ", TextToSpeechPlayer.Calls.Select(call => $"{call.LanguageCode}:{call.Text}"));
}
