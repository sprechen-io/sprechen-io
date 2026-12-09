using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.State;

namespace Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

/// <summary>
/// Startet die Erkennung des Aktivierungsworts in der ausgewählten Sprache.
/// Bereitet die Eingaben aus dem Assistentenkontext vor und übergibt sie an
/// <see cref="SpeechAssistantWakeWordRuntime"/>.
/// </summary>
internal sealed class ListenForWakeWordEffect(string? selectedIsoCode)
    : IStateEffect<SpeechAssistantEvent, SpeechAssistantContext>
{
    private readonly string? _selectedIsoCode = IsoCode.TryNormalizeIso6391(selectedIsoCode);

    public async ValueTask ExecuteAsync(
        SpeechAssistantContext context,
        IEventDispatcher<SpeechAssistantEvent> dispatcher,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(dispatcher);

        if (string.IsNullOrWhiteSpace(_selectedIsoCode))
        {
            return;
        }

        await SpeechAssistantVoiceInputPauseTerminal
            .CompleteExpectedAsync(
                async pauseCancellationToken =>
                    await context.InteractionDependencies.WakeWordRuntime
                        .RunAsync(
                            _selectedIsoCode,
                            CreateWakeRuntimeContext(context, _selectedIsoCode),
                            dispatcher,
                            pauseCancellationToken)
                        .ConfigureAwait(false),
                cancellationToken)
            .ConfigureAwait(false);
    }

    private static WakeRuntimeContext CreateWakeRuntimeContext(SpeechAssistantContext context, string selectedIsoCode)
    {
        var interaction = context.InteractionDependencies;
        var wakeWord = interaction.WakeWordDependencies;
        var wakeWordInteraction = wakeWord.InteractionDependencies;
        var languageState = context.SetupDependencies.UserLanguageState;
        return new WakeRuntimeContext(
            wakeWord.CreateDetectionDependencies(),
            new WakeRuntimeCaptureDependencies(
                interaction.Capture.SpeechRecognitionWorker,
                wakeWordInteraction.SegmentStreamSource),
            new WakeRuntimeFeedbackDependencies(
                interaction.SpeechInteractionSignals,
                playback: new(interaction.Playback.EarconPlayer, interaction.Playback.TextToSpeechPlayer),
                guidance: new(
                    SpeechAssistantWakeWordRuntime.TryBuildRecoveryGuidance(selectedIsoCode, languageState),
                    SpeechAssistantWakeWordRuntime.BuildMicrophoneAvailabilityGuidance(
                        selectedIsoCode,
                        languageState.SelectedPolitenessLevel ?? PolitenessLevel.Formal)),
                diagnostics: new(
                    wakeWordInteraction.WakeWordTelemetrySink,
                    wakeWordInteraction.WakeMissDiagnosticsReporter)));
    }
}
