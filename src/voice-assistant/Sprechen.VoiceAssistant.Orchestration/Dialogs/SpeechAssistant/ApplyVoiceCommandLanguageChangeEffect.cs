using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.State;

namespace Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

/// <summary>
/// Wendet einen Sprachwechsel über den Einstellungsablauf an und meldet das Ergebnis an den
/// Reducer, damit dieser den Dialog fortsetzen oder zur Aktivierungsbereitschaft zurückkehren kann.
/// </summary>
internal sealed class ApplyVoiceCommandLanguageChangeEffect(string targetIsoCode, string? correlationId = null)
    : IStateEffect<SpeechAssistantEvent, SpeechAssistantContext>
{
    private static readonly VoiceCommandPreferenceChange PreferenceChange = new(
        SpeechAssistantTraceScope.LanguageChangeEffect,
        SpeechErrorCode.VoiceCommandLanguageChangeFailed,
        "Applying in-session language change failed.",
        static () => new SpeechAssistantVoiceCommandLanguageChangeFailedEvent());

    private readonly string _targetIsoCode = IsoCode.TryNormalizeIso6391(targetIsoCode)
        ?? throw new ArgumentException("Expected ISO 639-1 language code.", nameof(targetIsoCode));

    public ValueTask ExecuteAsync(
        SpeechAssistantContext context,
        IEventDispatcher<SpeechAssistantEvent> dispatcher,
        CancellationToken cancellationToken)
        => PreferenceChange.ExecuteAsync(
            context,
            dispatcher,
            cancellationToken,
            correlationId,
            $"Applying in-session language change to isoCode={_targetIsoCode}.",
            PersistAsync);

    private async ValueTask<(string TraceMessage, Func<SpeechAssistantEvent> CreateEvent)> PersistAsync(
        IUserLanguageSettingsWorkflow workflow,
        CancellationToken cancellationToken)
    {
        var settings = await workflow
            .SaveSelectedLanguageAsync(_targetIsoCode, cancellationToken)
            .ConfigureAwait(false);
        var normalizedIsoCode = IsoCode.TryNormalizeIso6391(settings.SelectedIsoCode)
            ?? throw new InvalidOperationException("Expected workflow to persist a normalized ISO 639-1 language code.");

        return ($"In-session language change persisted as isoCode={normalizedIsoCode}.",
            () => new SpeechAssistantVoiceCommandLanguageChangedEvent(normalizedIsoCode));
    }
}
