using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.SelectionDialogRuntime.Dialogs.SpeechAssistant;

/// <summary>
/// Hält Formularbestand, erfüllte Voraussetzungen und Ansagevorgaben einer Auswahl zusammen. Die
/// beteiligten Fabriken greifen dadurch auf denselben Sitzungskontext zu.
/// </summary>
internal sealed record FormSelectionDialogSession
{
    private readonly FormsCatalogDialogPromptRuntime _promptRuntime;

    public FormSelectionDialogSession(
        FormsCatalog catalog,
        List<FormInfo> forms,
        FormsCatalogDialogPromptRuntime promptRuntime,
        FormSelectionTransitionContext transitionContext)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(forms);
        ArgumentNullException.ThrowIfNull(promptRuntime);
        ArgumentNullException.ThrowIfNull(transitionContext);

        Catalog = catalog;
        Forms = forms;
        _promptRuntime = promptRuntime;
        TransitionContext = transitionContext;
    }

    public FormsCatalog Catalog { get; }

    public List<FormInfo> Forms { get; }

    public CatalogPromptContext PromptContext => _promptRuntime.PromptContext;

    public SelectionDialogInteractionSettings InteractionSettings => _promptRuntime.InteractionSettings;

    public PolitenessLevel PolitenessLevel => _promptRuntime.PolitenessLevel;

    public string IsoCode => _promptRuntime.IsoCode;

    public int NoInputTimeoutMs => _promptRuntime.NoInputTimeoutMs;

    public int MaxRetries => _promptRuntime.MaxRetries;

    public FormSelectionTransitionContext TransitionContext { get; }
}
