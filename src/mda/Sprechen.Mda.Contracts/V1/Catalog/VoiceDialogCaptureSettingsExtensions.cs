namespace Sprechen.Mda.Contracts.V1.Catalog;

/// <summary>
/// Ermittelt Wartezeit, Wiederholungen und Bestätigungsregeln für die Spracheingabe.
/// </summary>
public static class VoiceDialogCaptureSettingsExtensions
{
    /// <summary>
    /// Liefert die Wartezeit ohne Eingabe in Millisekunden oder den angegebenen Standardwert.
    /// </summary>
    public static int GetNoInputTimeoutMs(
        this VoiceDialogSettings settings,
        int defaultValue = CatalogVoiceDialogSettingBounds.NoInputTimeoutMsDefault)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.NoInputTimeoutMs ?? defaultValue;
    }

    /// <summary>
    /// Liefert die Höchstzahl der Wiederholungen oder den angegebenen Standardwert.
    /// </summary>
    public static int GetMaxRetries(
        this VoiceDialogSettings settings,
        int defaultValue = CatalogVoiceDialogSettingBounds.MaxRetriesDefault)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.MaxRetries ?? defaultValue;
    }

    /// <summary>
    /// Liefert die Bestätigungsregel oder den angegebenen Standardwert.
    /// </summary>
    public static ConfirmationPolicy GetConfirmationPolicy(
        this VoiceDialogSettings settings,
        ConfirmationPolicy defaultValue = CatalogVoiceDialogSettingBounds.ConfirmationPolicyDefault)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.ConfirmationPolicy ?? defaultValue;
    }

    /// <summary>
    /// Liefert die STT-Annahmeschwelle in Prozent oder den angegebenen Standardwert.
    /// </summary>
    public static int GetSttMinConfidenceToAccept(
        this VoiceDialogSettings settings,
        int defaultValue = CatalogVoiceDialogSettingBounds.SttMinConfidenceToAcceptDefault)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.SttMinConfidenceToAccept ?? defaultValue;
    }

    /// <summary>
    /// Liefert die STT-Schwelle für Rückfragen in Prozent oder den angegebenen Standardwert.
    /// </summary>
    public static int GetSttMinConfidenceToConfirm(
        this VoiceDialogSettings settings,
        int defaultValue = CatalogVoiceDialogSettingBounds.SttMinConfidenceToConfirmDefault)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.SttMinConfidenceToConfirm ?? defaultValue;
    }
}
