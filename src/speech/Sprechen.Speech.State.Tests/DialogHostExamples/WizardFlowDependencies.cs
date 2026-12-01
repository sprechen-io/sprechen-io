namespace Sprechen.Speech.State.Tests.DialogHostExamples;

internal sealed class WizardFlowDependencies
{
    public WizardFlowDependencies(
        IDialogHost<WizardEvent> host,
        WizardContext context,
        WizardFormsCatalog catalog)
    {
        Host = host ?? throw new ArgumentNullException(nameof(host));
        Context = context ?? throw new ArgumentNullException(nameof(context));
        Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
    }

    public IDialogHost<WizardEvent> Host { get; }

    public WizardContext Context { get; }

    public WizardFormsCatalog Catalog { get; }
}
