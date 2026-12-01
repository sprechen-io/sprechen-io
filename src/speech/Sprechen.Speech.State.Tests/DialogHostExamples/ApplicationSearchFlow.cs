using Sprechen.Speech.State;

namespace Sprechen.Speech.State.Tests.DialogHostExamples;

internal sealed class ApplicationSearchFlow(WizardFlowDependencies dependencies) : IDialogFlow<WizardEvent>
{
    private HashSet<string> _lastResultIds = new(StringComparer.OrdinalIgnoreCase);

    public bool IsDisposed { get; private set; }

    public ValueTask OnActivatedAsync(CancellationToken cancellationToken)
    {
        var prompt = WizardLocalization.Pick(
            dependencies.Context.SelectedLanguageCode,
            german: "Welche Anwendung möchten Sie öffnen? Bitte sagen Sie den Namen.",
            english: "Which application do you want to open? Please say its name.");

        dependencies.Context.Prompts.Add(prompt);
        return ValueTask.CompletedTask;
    }

    public ValueTask OnDeactivatedAsync(CancellationToken cancellationToken) => ValueTask.CompletedTask;

    public async ValueTask DispatchAsync(WizardEvent @event, DispatchMode mode, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(@event);
        var context = dependencies.Context;

        if (@event is WizardApplicationSearchRequestedEvent searchRequested)
        {
            var language = context.SelectedLanguageCode ?? "en";
            var results = dependencies.Catalog.Search(language, searchRequested.Query);
            _lastResultIds = results.Select(result => result.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (results.Count == 0)
            {
                context.Prompts.Add(WizardLocalization.Pick(language, "Keine Anwendung gefunden.", "No application found."));
                return;
            }

            var foundList = string.Join(", ", results.Select(result => result.DisplayName));
            context.Prompts.Add(WizardLocalization.Pick(language, $"Gefunden: {foundList}.", $"Found: {foundList}."));
            return;
        }

        if (@event is WizardApplicationSelectedEvent selectedEvent)
        {
            if (_lastResultIds.Count == 0)
            {
                context.Prompts.Add(WizardLocalization.Pick(context.SelectedLanguageCode, "Bitte zuerst suchen.", "Please search first."));
                return;
            }

            if (!_lastResultIds.Contains(selectedEvent.ApplicationId))
            {
                context.Prompts.Add(WizardLocalization.Pick(context.SelectedLanguageCode, "Diese Anwendung wurde nicht gefunden.", "That application was not found."));
                return;
            }

            var app = dependencies.Catalog.GetById(selectedEvent.ApplicationId);
            context.SetSelectedApplication(app.Id);

            var appName = app.Names.TryGetValue(context.SelectedLanguageCode ?? "en", out var localized) ? localized : app.Id;
            context.Prompts.Add(WizardLocalization.Pick(context.SelectedLanguageCode, $"Anwendung geladen: {appName}.", $"Application loaded: {appName}."));

            await dependencies.Host.ReplaceTopAsync(new FormFillFlow(context, app), cancellationToken);
        }
    }

    public ValueTask DisposeAsync()
    {
        IsDisposed = true;
        return ValueTask.CompletedTask;
    }
}


