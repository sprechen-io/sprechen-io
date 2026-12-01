using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.State;

namespace Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

/// <summary>
/// Wendet eine geänderte Anrede über den Einstellungsablauf an und meldet Erfolg oder Fehler an den
/// Reducer, der den weiteren Dialog bestimmt.
/// </summary>
internal sealed class ApplyVoiceCommandPolitenessChangeEffect(PolitenessLevel targetPolitenessLevel, string? correlationId = null)
    : IStateEffect<SpeechAssistantEvent, SpeechAssistantContext>
{
    private static readonly VoiceCommandPreferenceChange PreferenceChange = new(
        SpeechAssistantTraceScope.PolitenessChangeEffect,
        SpeechErrorCode.VoiceCommandPolitenessChangeFailed,
        "Applying in-session politeness change failed.",
        static () => new SpeechAssistantVoiceCommandPolitenessChangeFailedEvent());

    private readonly PolitenessLevel _targetPolitenessLevel = targetPolitenessLevel;

    public ValueTask ExecuteAsync(
        SpeechAssistantContext context,
        IEventDispatcher<SpeechAssistantEvent> dispatcher,
        CancellationToken cancellationToken)
        => PreferenceChange.ExecuteAsync(
            context,
            dispatcher,
            cancellationToken,
            correlationId,
            $"Applying in-session politeness change to level={_targetPolitenessLevel}.",
            PersistAsync);

    private async ValueTask<(string TraceMessage, Func<SpeechAssistantEvent> CreateEvent)> PersistAsync(
        IUserLanguageSettingsWorkflow workflow,
        CancellationToken cancellationToken)
    {
        var settings = await workflow
            .SaveSelectedPolitenessAsync(_targetPolitenessLevel, cancellationToken)
            .ConfigureAwait(false);
        var selectedPolitenessLevel = settings.SelectedPolitenessLevel
            ?? throw new InvalidOperationException("Expected workflow to persist a politeness selection.");

        return ($"In-session politeness change persisted as level={selectedPolitenessLevel}.",
            () => new SpeechAssistantVoiceCommandPolitenessChangedEvent(selectedPolitenessLevel));
    }
}
