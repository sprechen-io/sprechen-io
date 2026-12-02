namespace Sprechen.Mda.Contracts.V1.Catalog;

/// <summary>
/// Ermittelt Fortschrittseinstellungen und die Sperrzeit nach einem Abbruch.
/// </summary>
public static class VoiceDialogProgressSettingsExtensions
{
    /// <summary>
    /// Liefert, ob nach der Wertübernahme automatisch weitergegangen wird, oder den angegebenen Standardwert.
    /// </summary>
    public static bool GetAutoAdvanceAfterCommit(
        this VoiceDialogSettings settings,
        bool defaultValue = CatalogVoiceDialogSettingBounds.AutoAdvanceAfterCommitDefault)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.AutoAdvanceAfterCommit ?? defaultValue;
    }

    /// <summary>
    /// Liefert die Berechnungsgrundlage für Fortschritt oder den angegebenen Standardwert.
    /// </summary>
    public static ProgressCalculationBasis GetProgressCalculationBasis(
        this VoiceDialogSettings settings,
        ProgressCalculationBasis defaultValue = CatalogVoiceDialogSettingBounds.ProgressCalculationBasisDefault)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.ProgressCalculationBasis ?? defaultValue;
    }

    /// <summary>
    /// Liefert die Sperrzeit nach einem Abbruch in Millisekunden oder den angegebenen Standardwert.
    /// </summary>
    public static int GetCancelRefractoryMs(
        this VoiceDialogSettings settings,
        int defaultValue = CatalogVoiceDialogSettingBounds.CancelRefractoryMsDefault)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings.CancelRefractoryMs ?? defaultValue;
    }

    /// <summary>
    /// Liefert die wirksame Sperrzeit nach einem Abbruch als TimeSpan.
    /// </summary>
    public static TimeSpan GetCancelRefractoryDuration(this VoiceDialogSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return TimeSpan.FromMilliseconds(settings.GetCancelRefractoryMs());
    }
}
