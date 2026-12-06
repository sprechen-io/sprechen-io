namespace Sprechen.Forms.ViewComponents;

/// <summary>
/// Erzeugt Links zur Formularauswahl mit Anwendung, Formular und Sprache,
/// ohne Teilnehmerkennung oder andere Studienparameter in der Query-Zeichenfolge.
/// </summary>
internal static class FormNavigationUrlBuilder
{
    public static string Build(string applicationId, string formId, string language)
    {
        return $"/?app={Uri.EscapeDataString(applicationId)}&form={Uri.EscapeDataString(formId)}&lang={Uri.EscapeDataString(language)}";
    }
}
