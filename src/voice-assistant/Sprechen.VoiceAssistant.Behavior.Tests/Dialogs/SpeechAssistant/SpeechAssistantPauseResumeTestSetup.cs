using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Speech.App.Contracts.Dialogs.VoiceInterface;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal sealed class SpeechAssistantPauseResumeTestSetup
{
    internal const string ApplicationId = "test-app";
    internal const string FormId = "main-form";

    internal ClientMessageBusSpeechInteractionSignals InteractionSignals { get; }
    internal QueuedSpeechInputClient SpeechInputClient { get; }
    internal RecordingTextToSpeechPlayer TextToSpeechPlayer { get; }
    internal RecordingEarconPlayer EarconPlayer { get; }
    internal Func<IReadOnlyList<string>> ReadFeedback { get; }
    internal UserLanguageState UserLanguageState { get; }

    internal SpeechAssistantPauseResumeTestSetup(SpeechAssistantEndToEndFixture fixture, TimeSpan responseDelay)
    {
        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        InteractionSignals = new ClientMessageBusSpeechInteractionSignals(messageBus);
        SpeechInputClient = new QueuedSpeechInputClient(responseDelay);
        (TextToSpeechPlayer, EarconPlayer, ReadFeedback) = fixture.CreateFeedbackRecorders();
        UserLanguageState = new UserLanguageState();
        UserLanguageState.SetSelectedIsoCode("de");
    }

    internal string EnableSpokenFailureFeedback()
    {
        var expectedFailureText = ResolveResourceText(
            VoiceInterfaceResourceIds.SpeechCaptureFailureVoiceCommandDialogFailed,
            "de");
        _ = InteractionSignals.SubscribeToFailures(message =>
        {
            var resourceId = message.ErrorCode == SpeechErrorCode.VoiceCommandDialogFailed
                ? VoiceInterfaceResourceIds.SpeechCaptureFailureVoiceCommandDialogFailed
                : VoiceInterfaceResourceIds.SpeechCaptureFailureDefault;
            var text = ResolveResourceText(resourceId, UserLanguageState.SelectedIsoCode ?? "de");
            return new ValueTask(TextToSpeechPlayer.SpeakAsync(text, UserLanguageState.SelectedIsoCode ?? "de", CancellationToken.None));
        });
        return expectedFailureText;
    }

    internal SpeechAssistantService CreateAssistant(IVoiceCommandDialog voiceCommandDialog)
    {
        var assistantContext = SpeechAssistantContextTestFactory.Create(
            InteractionSignals,
            SpeechAssistantContextTestFactory.CreateSetup(UserLanguageState),
            new(SpeechInputClient),
            new(TextToSpeechPlayer, EarconPlayer),
            new FixedWakeWordProvider(["Okay"]),
            SpeechAssistantContextTestFactory.CreateDialogs(
                new FixedFormsCatalogDialog(ApplicationId, "Test Application", 1, FormId),
                new FixedFormSelectionDialog(FormId),
                voiceCommandDialog),
            NullLogger<SpeechAssistantService>.Instance);

        return new SpeechAssistantService(assistantContext);
    }

    private static string ResolveResourceText(string resourceId, string isoCode)
    {
        Assert.True(VoiceInterfaceModelCatalog.Resources.TryGetResourceText(resourceId, isoCode, out var text));
        return text;
    }
}
