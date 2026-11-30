using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.Speech.TestDoubles;

internal static class FormSelectionTestCatalog
{
    internal static FormsCatalog Create(
        VoiceDialogSettings settings,
        ApplicationDescriptor application,
        List<string> supportedLanguages,
        FormsCatalogIntentTestCatalog.IntentVariant intentVariant,
        List<CatalogVoicePrompt> prompts)
    {
        var selectionDialog = FormsCatalogIntentTestCatalog.CreateSelectionDialog(supportedLanguages, intentVariant);
        selectionDialog.Prompts = prompts;
        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            VoiceDialogSettings = settings,
            SelectionDialog = selectionDialog,
            Applications = [application]
        };
    }

    internal static ApplicationDescriptor CreateApplication(
        string applicationId,
        string language,
        params (string Id, string DisplayName)[] forms)
    {
        return new ApplicationDescriptor
        {
            ApplicationId = applicationId,
            DisplayName = new LocalizedText { [language] = applicationId },
            Description = new LocalizedText { [language] = applicationId },
            SupportedLanguages = [language],
            DefaultLanguage = language,
            Forms = forms.Select(form => new FormDescriptor
            {
                FormId = FormId.From(form.Id),
                DisplayName = new LocalizedText { [language] = form.DisplayName },
                Description = new LocalizedText { [language] = form.DisplayName },
                LatestContractVersion = "1",
                AvailableContractVersions = ["1"]
            }).ToList()
        };
    }

    internal static CatalogVoicePrompt CreatePrompt(string promptId, params (string LanguageCode, string Text)[] entries)
    {
        var localizedText = new LocalizedText();
        foreach (var (languageCode, text) in entries)
        {
            localizedText[languageCode] = text;
        }

        return new CatalogVoicePrompt
        {
            PromptId = promptId,
            Text = localizedText
        };
    }

    internal static CatalogVoicePrompt FormSingle()
        => CreatePrompt(
            "catalog.form.single",
            ("de", "Starte Formular {{name}}."),
            ("en", "Starting form {{name}}."));

    internal static CatalogVoicePrompt FormListItem()
        => CreatePrompt(
            "catalog.form.list.item",
            ("de", "Nummer {{number}}: {{name}}."),
            ("en", "Number {{number}}: {{name}}."));

    internal static CatalogVoicePrompt FormConfirmation()
        => CreatePrompt(
            "catalog.form.confirmation",
            ("de", "{{name}}. Ist das richtig?"),
            ("en", "{{name}}. Is that correct?"));

    internal static CatalogVoicePrompt FormLowConfidenceConfirm()
        => CreatePrompt(
            "catalog.form.lowConfidence.confirm",
            ("de", "Ich habe {{name}} verstanden. Ist das richtig?"),
            ("en", "I understood {{name}}. Is that correct?"));

    internal static CatalogVoicePrompt FormLaunch()
        => CreatePrompt(
            "catalog.form.launch",
            ("de", "Starte {{name}}."),
            ("en", "Starting {{name}}."));

    internal static CatalogVoicePrompt FormCancelled()
        => CreatePrompt(
            "catalog.form.cancelled",
            ("de", "Formularauswahl abgebrochen."),
            ("en", "Form selection cancelled."));

    internal static CatalogVoicePrompt FormNoInput()
        => CreatePrompt(
            "catalog.form.noInput",
            ("de@formal", "Ich habe nichts gehört. Bitte sprechen Sie noch einmal."),
            ("de@informal", "Ich habe nichts gehört. Bitte sprich noch einmal."),
            ("en", "I didn't hear anything. Please speak again."));

    internal static CatalogVoicePrompt FormReListen()
        => CreatePrompt(
            ApplicationSelectionRequiredPromptId.FormReListen,
            ("de", "Verstanden. Ich höre weiter zu."),
            ("en", "Got it. I am still listening."));

    internal static CatalogVoicePrompt FormNoForms()
        => CreatePrompt(
            "catalog.form.noForms",
            ("de", "Diese Anwendung hat keine Formulare."),
            ("en", "This application has no forms."));

    internal static CatalogVoicePrompt FormNoMatch()
        => CreatePrompt(
            "catalog.form.noMatch",
            ("de", "{{name}} wurde nicht gefunden."),
            ("en", "{{name}} was not found."));
}
