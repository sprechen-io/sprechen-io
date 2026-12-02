using System.Collections.Immutable;
using Moq;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SelectionDialogLaunchScript;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal sealed class SpeechAssistantWorkflowCatalog
{
    private readonly TaskCompletionSource<bool> _catalogCalled = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<bool> _voiceCommandCalled = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Mock<IFormsCatalogDialog> Catalog { get; } = new(MockBehavior.Strict);
    public Mock<IVoiceCommandDialog> VoiceCommand { get; } = new(MockBehavior.Strict);
    public Task CatalogCalled => _catalogCalled.Task;
    public Task VoiceCommandCalled => _voiceCommandCalled.Task;

    public void ExpectSeededSelection(FormsCatalogDialogResult selection)
    {
        ExpectSeededCatalog(Catalog, InlineWakeWordSeed)
            .Callback(() => _catalogCalled.TrySetResult(true))
            .ReturnsAsync(selection);
    }

    public void ExpectAnnouncementSelection()
    {
        ExpectCatalogAnnouncement(Catalog)
            .Callback(() => _catalogCalled.TrySetResult(true))
            .ReturnsAsync(FormsCatalogDialogResult.Selected("test-app", "Beispiel", 1, "test-form"));
    }

    public void ExpectVoiceCommandSubmission(string isoCode)
    {
        VoiceCommand
            .Setup(dialog => dialog.ExecuteAsync(
                isoCode,
                "test-app",
                "test-form",
                It.IsAny<SpeechAssistantApplicationSessionState>(),
                It.IsAny<IReadOnlyDictionary<string, string>>(),
                It.IsAny<CancellationToken>()))
            .Callback(() => _voiceCommandCalled.TrySetResult(true))
            .ReturnsAsync(VoiceCommandLifecycleResults.Submitted(
                "test-app",
                "test-form",
                ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase)));
    }
}
