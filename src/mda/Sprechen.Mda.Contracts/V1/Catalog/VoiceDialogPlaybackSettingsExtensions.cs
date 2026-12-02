namespace Sprechen.Mda.Contracts.V1.Catalog;

/// <summary>
/// Ermittelt Einstellungen für Sprachausgaben und deren Unterbrechung.
/// </summary>
public static class VoiceDialogPlaybackSettingsExtensions
{
    /// <summary>
    /// Liefert den Faktor der Sprechgeschwindigkeit oder den angegebenen Standardwert.
    /// </summary>
    public static double GetSpeechRate(
        this VoiceDialogSettings settings,
        double defaultValue = CatalogVoiceDialogSettingBounds.SpeechRateDefault)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.SpeechRate ?? defaultValue;
    }

    /// <summary>
    /// Liefert die Pause zwischen Einträgen in Millisekunden oder den angegebenen Standardwert.
    /// </summary>
    public static int GetPauseBetweenItemsMs(
        this VoiceDialogSettings settings,
        int defaultValue = CatalogVoiceDialogSettingBounds.PauseBetweenItemsMsDefault)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.PauseBetweenItemsMs ?? defaultValue;
    }

    /// <summary>
    /// Liefert, ob Sprachausgaben unterbrochen werden dürfen, oder den angegebenen Standardwert.
    /// </summary>
    public static bool GetAllowBargeIn(
        this VoiceDialogSettings settings,
        bool defaultValue = CatalogVoiceDialogSettingBounds.AllowBargeInDefault)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.AllowBargeIn ?? defaultValue;
    }

    /// <summary>
    /// Liefert die Höflichkeitsstufe oder den angegebenen Standardwert.
    /// </summary>
    public static PolitenessLevel GetPolitenessLevel(
        this VoiceDialogSettings settings,
        PolitenessLevel defaultValue = CatalogVoiceDialogSettingBounds.PolitenessLevelDefault)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.PolitenessLevel ?? defaultValue;
    }
}
