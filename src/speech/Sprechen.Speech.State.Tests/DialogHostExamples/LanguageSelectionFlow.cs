using Sprechen.Speech.State;

namespace Sprechen.Speech.State.Tests.DialogHostExamples;

internal sealed class LanguageSelectionFlow(WizardFlowDependencies dependencies) : IDialogFlow<WizardEvent>
{
    public bool IsDisposed { get; private set; }

    public ValueTask OnActivatedAsync(CancellationToken cancellationToken)
    {
        var context = dependencies.Context;
        var languageOptions = string.Join(", ", context.SupportedLanguages.Select(lang => lang.DisplayName));
        context.Prompts.Add($"Bitte Sprache wählen: {languageOptions}.");
        return ValueTask.CompletedTask;
    }

    public ValueTask OnDeactivatedAsync(CancellationToken cancellationToken) => ValueTask.CompletedTask;

    public async ValueTask DispatchAsync(WizardEvent @event, DispatchMode mode, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(@event);

        if (@event is not WizardLanguageSelectedEvent languageSelected)
        {
            return;
        }

        var context = dependencies.Context;
        context.SetSelectedLanguage(languageSelected.LanguageCode);

        var chosen = context.SupportedLanguages.First(lang => lang.Code.Equals(languageSelected.LanguageCode, StringComparison.OrdinalIgnoreCase));
        context.Prompts.Add($"Sprache gesetzt: {chosen.DisplayName}.");

        await dependencies.Host.ReplaceTopAsync(new ApplicationSearchFlow(dependencies), cancellationToken);
    }

    public ValueTask DisposeAsync()
    {
        IsDisposed = true;
        return ValueTask.CompletedTask;
    }
}



