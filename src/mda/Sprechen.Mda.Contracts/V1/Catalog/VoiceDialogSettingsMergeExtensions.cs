namespace Sprechen.Mda.Contracts.V1.Catalog;

/// <summary>
/// Ergänzt Dialogeinstellungen aus einer zweiten Einstellungsquelle.
/// </summary>
public static class VoiceDialogSettingsMergeExtensions
{
    /// <summary>
    /// Ergänzt nicht gesetzte Einstellungen aus fallback. Fehlt auch dort ein Wert, bleibt er null.
    /// </summary>
    public static VoiceDialogSettings MergeWith(this VoiceDialogSettings settings, VoiceDialogSettings? fallback)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (fallback is null)
        {
            return settings;
        }

        return new VoiceDialogSettings
        {
            NoInputTimeoutMs = settings.NoInputTimeoutMs ?? fallback.NoInputTimeoutMs,
            MaxRetries = settings.MaxRetries ?? fallback.MaxRetries,
            ConfirmationPolicy = settings.ConfirmationPolicy ?? fallback.ConfirmationPolicy,
            SttMinConfidenceToAccept = settings.SttMinConfidenceToAccept ?? fallback.SttMinConfidenceToAccept,
            SttMinConfidenceToConfirm = settings.SttMinConfidenceToConfirm ?? fallback.SttMinConfidenceToConfirm,
            SpeechRate = settings.SpeechRate ?? fallback.SpeechRate,
            PauseBetweenItemsMs = settings.PauseBetweenItemsMs ?? fallback.PauseBetweenItemsMs,
            CancelRefractoryMs = settings.CancelRefractoryMs ?? fallback.CancelRefractoryMs,
            AllowBargeIn = settings.AllowBargeIn ?? fallback.AllowBargeIn,
            AutoAdvanceAfterCommit = settings.AutoAdvanceAfterCommit ?? fallback.AutoAdvanceAfterCommit,
            PolitenessLevel = settings.PolitenessLevel ?? fallback.PolitenessLevel,
            ProgressCalculationBasis = settings.ProgressCalculationBasis ?? fallback.ProgressCalculationBasis
        };
    }
}
