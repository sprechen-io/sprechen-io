using Moq;
using System.Collections.Immutable;
using Sprechen.Speech.Runtime.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal sealed class ActivatedTurnTraceDialogs
{
    private readonly TaskCompletionSource<bool> _voiceCommandCalled =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public ActivatedTurnTraceDialogs()
    {
        var catalogDialog = new Mock<IFormsCatalogDialog>(MockBehavior.Strict);
        catalogDialog
            .Setup(dialog => dialog.ExecuteAsync(
                "de",
                It.IsAny<string>(),
                It.Is<SpeechTranscript>(transcript =>
                    transcript.Text == "alpha" && transcript.ConfidencePercent == null),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(FormsCatalogDialogResult.Selected("test-app", "alpha", 1, "test-form"));

        var voiceCommandDialog = new Mock<IVoiceCommandDialog>(MockBehavior.Strict);
        voiceCommandDialog
            .Setup(dialog => dialog.ExecuteAsync(
                "de",
                "test-app",
                "test-form",
                It.IsAny<SpeechAssistantApplicationSessionState>(),
                It.IsAny<IReadOnlyDictionary<string, string>>(),
                It.IsAny<CancellationToken>()))
            .Callback(() => _voiceCommandCalled.TrySetResult(true))
            .ReturnsAsync(VoiceCommandDialogResult.Submitted(
                "test-app",
                "test-form",
                ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase)));

        Dependencies = SpeechAssistantContextTestFactory.CreateDialogs(
            catalogDialog.Object,
            new NoOpFormSelectionDialog(),
            voiceCommandDialog.Object);
    }

    public SpeechAssistantDialogDependencies Dependencies { get; }

    public Task<bool> VoiceCommandCalled => _voiceCommandCalled.Task;
}
