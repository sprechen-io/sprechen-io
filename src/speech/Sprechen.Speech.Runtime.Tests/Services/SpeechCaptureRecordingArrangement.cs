using Moq;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Services.SpeechCaptureClientTestSetup;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal static class SpeechCaptureRecordingArrangement
{
    internal static Mock<IUserSpeechBargeInHandler> CreateBargeInHandler(bool allowCaptureStarting = false)
    {
        var handler = new Mock<IUserSpeechBargeInHandler>(MockBehavior.Strict);
        if (allowCaptureStarting)
        {
            handler.Setup(candidate => candidate.OnSpeechCaptureStartingAsync(It.IsAny<CancellationToken>()))
                .Returns(ValueTask.CompletedTask);
        }

        return handler;
    }

    internal static async Task<(SpeechCaptureClient Client, InMemoryBrowserDebugConsole DebugConsole)>
        CreateRecordingClientAsync(
            ScriptedMicrophoneRecording recording,
            IUserSpeechBargeInHandler bargeInHandler,
            ITextToSpeechPlaybackState playbackState,
            CaptureClientTestOptions? options = null)
    {
        var debugConsole = await InMemoryBrowserDebugConsole.CreateEnabledAsync();
        var client = CreateClient(CreateRecorder(recording).Object, bargeInHandler, playbackState, debugConsole, options);
        return (client, debugConsole);
    }

    internal static async Task<(
        SpeechCaptureClient Client,
        InMemoryBrowserDebugConsole DebugConsole,
        Mock<IUserSpeechBargeInHandler> BargeInHandler)> CreateRecordingClientWithActivePlaybackAsync(
            ScriptedMicrophoneRecording recording,
            bool allowCaptureStarting = false)
    {
        var bargeInHandler = CreateBargeInHandler(allowCaptureStarting);
        var (client, debugConsole) = await CreateRecordingClientAsync(
            recording, bargeInHandler.Object, CreateTextToSpeechPlaybackState(playing: true).Object);
        return (client, debugConsole, bargeInHandler);
    }

    internal static Task WaitForCaptureArmedAsync(
        InMemoryBrowserDebugConsole debugConsole,
        SpeechCaptureMode mode,
        SpeechCaptureStartContext startContext,
        CancellationToken cancellationToken = default)
        => debugConsole.WaitForEntryAsync(
            $"speech-capture: capture armed mode={mode} startContext={startContext}",
            TimeSpan.FromSeconds(1),
            cancellationToken);
}
