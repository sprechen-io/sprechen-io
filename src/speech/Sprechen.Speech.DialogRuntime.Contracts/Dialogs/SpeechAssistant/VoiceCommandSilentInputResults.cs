namespace Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

/// <summary>Erzeugt Ergebnisse für den Wechsel zur stillen Eingabe.</summary>
public static class VoiceCommandSilentInputResults
{
    public static VoiceCommandDialogResult SilentInputRequested(
        FormSilentInputEligibilityProjection projection)
    {
        ArgumentNullException.ThrowIfNull(projection);
        ArgumentException.ThrowIfNullOrWhiteSpace(projection.FieldId);

        return new VoiceCommandDialogResult
        {
            Outcome = EvaluationOutcome.Aborted,
            AbortReason = EvaluationAbortReason.Abandoned,
            WasPaused = true,
            IsSilentInputRequested = true,
            SilentInputEligibility = projection
        };
    }
}
