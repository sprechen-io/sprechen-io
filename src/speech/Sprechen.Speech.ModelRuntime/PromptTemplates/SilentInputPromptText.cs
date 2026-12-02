namespace Sprechen.Speech.ModelRuntime.PromptTemplates;

/// <summary>Löst Rückmeldungen für den Wechsel zur stillen Eingabe auf.</summary>
public static class SilentInputPromptText
{
    public static string GetSilentInputReadyPrompt(string isoCode)
        => DialogFlowPromptTemplates.ResolvePrompt(isoCode, FormDialogPromptIds.SilentInputReady, new Dictionary<string, string?>());

    public static string GetSilentInputUnavailablePrompt(string isoCode)
        => DialogFlowPromptTemplates.ResolvePrompt(isoCode, FormDialogPromptIds.SilentInputUnavailable, new Dictionary<string, string?>());

    public static string GetSilentInputStateChangedPrompt(string isoCode)
        => DialogFlowPromptTemplates.ResolvePrompt(isoCode, FormDialogPromptIds.SilentInputStateChanged, new Dictionary<string, string?>());
}
