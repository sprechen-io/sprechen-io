using System.Collections.Immutable;
using Moq;
using Moq.Language.Flow;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SelectionDialogLaunchScript
{
    internal const string SelectedIsoCode = "de";
    internal const string SelectedApplicationId = "app.alpha";

    internal static readonly SpeechTranscript InlineWakeWordSeed = new("alpha", ConfidencePercent: null);

    internal static RunFormSelectionDialogEffect CreateFormSelectionEffect(string? applicationId)
        => new(SelectedIsoCode, applicationId, ImmutableHashSet.Create<string>(StringComparer.OrdinalIgnoreCase));

    internal static ISetup<IFormsCatalogDialog, Task<FormsCatalogDialogResult>> ExpectCatalogAnnouncement(
        Mock<IFormsCatalogDialog> catalogDialog)
        => catalogDialog.Setup(dialog => dialog.ExecuteAsync(
            SelectedIsoCode, It.IsAny<string>(), It.IsAny<CancellationToken>()));

    internal static ISetup<IFormsCatalogDialog, Task<FormsCatalogDialogResult>> ExpectSeededCatalog(
        Mock<IFormsCatalogDialog> catalogDialog,
        SpeechTranscript seed)
        => catalogDialog.Setup(dialog => dialog.ExecuteAsync(
            SelectedIsoCode,
            It.IsAny<string>(),
            It.Is<SpeechTranscript>(transcript =>
                transcript.Text == seed.Text && transcript.ConfidencePercent == seed.ConfidencePercent),
            It.IsAny<CancellationToken>()));
}
