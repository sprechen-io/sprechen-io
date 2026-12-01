using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Speech.App.Contracts.Dialogs.SpeechAssistant;
using Sprechen.Speech.App.Contracts.PromptTemplates;

namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>
/// Übersetzt Zähler und Positionsangaben der Statusmomentaufnahme in lokalisierte Textteile.
/// Wird nur der Fortschritt bei Pflichtfeldern genannt, ergänzt er einen Hinweis auf vorhandene optionale Felder.
/// </summary>
internal static class FormStatusPromptTextFormatter
{
    public static string FormatProgressText(
        FormContract? contract,
        FormStatusSnapshot status,
        ProgressCalculationBasis basis,
        string isoCode,
        PolitenessLevel politenessLevel)
    {
        if (basis == ProgressCalculationBasis.RequiredFieldsOnly)
        {
            return FormatRequiredFieldsProgress(contract, status, isoCode, politenessLevel);
        }

        if (basis == ProgressCalculationBasis.FieldGroupBased)
        {
            return FormatCountedProgress(
                contract,
                status.Progress.FieldGroupBased,
                FormDialogPromptIds.StatusProgressFieldGroupWithTotal,
                FormDialogPromptIds.StatusProgressFieldGroupNone,
                isoCode,
                politenessLevel);
        }

        return FormatCountedProgress(
            contract,
            status.Progress.AllFields,
            FormDialogPromptIds.StatusProgressFieldWithTotal,
            FormDialogPromptIds.StatusProgressFieldNone,
            isoCode,
            politenessLevel);
    }

    public static string FormatFieldGroupText(
        FormContract? contract,
        FormStatusSnapshot status,
        string isoCode,
        PolitenessLevel politenessLevel)
    {
        // Ein fehlender Gruppentitel darf hier nicht durch die technische Gruppenkennung im
        // Sprechtext ersetzt werden. Bei vorhandener Gruppenanzahl wird die Position genannt,
        // andernfalls eine lokalisierte allgemeine Variante.
        var hasTitle = !string.IsNullOrWhiteSpace(status.CurrentFieldGroupTitle);
        var hasIndex = status.Navigation.TotalFieldGroups > 0;

        if (hasIndex)
        {
            var parameters = new Dictionary<string, string?>
            {
                [FormPromptTemplateParameterNames.FieldGroupIndex] = status.Navigation.CurrentFieldGroupIndex.ToString(System.Globalization.CultureInfo.InvariantCulture),
                [FormPromptTemplateParameterNames.Total] = status.Navigation.TotalFieldGroups.ToString(System.Globalization.CultureInfo.InvariantCulture)
            };
            var promptId = FormDialogPromptIds.StatusFieldGroupWithIndexNoTitle;
            if (hasTitle)
            {
                parameters[FormPromptTemplateParameterNames.FieldGroupTitle] = status.CurrentFieldGroupTitle;
                promptId = FormDialogPromptIds.StatusFieldGroupWithIndex;
            }

            return FormStatusPromptResolver.ResolveOrFallback(contract, promptId, isoCode, politenessLevel, parameters);
        }

        return hasTitle
            ? FormStatusPromptResolver.ResolveOrFallback(
                contract,
                FormDialogPromptIds.StatusFieldGroupWithoutIndex,
                isoCode,
                politenessLevel,
                new Dictionary<string, string?>
                {
                    [FormPromptTemplateParameterNames.FieldGroupTitle] = status.CurrentFieldGroupTitle
                })
            : FormStatusPromptResolver.ResolveOrFallback(
                contract,
                FormDialogPromptIds.StatusFieldGroupNone,
                isoCode,
                politenessLevel);
    }

    public static string GetCurrentFieldText(
        FormContract? contract,
        FormStatusSnapshot status,
        string isoCode,
        PolitenessLevel politenessLevel)
        => string.IsNullOrWhiteSpace(status.CurrentFieldLabel)
            ? FormStatusPromptResolver.ResolveOrFallback(
                contract,
                FormDialogPromptIds.StatusCurrentFieldNone,
                isoCode,
                politenessLevel)
            : status.CurrentFieldLabel;

    public static string GetAddressingPrefix(
        FormContract? contract,
        string isoCode,
        PolitenessLevel politenessLevel)
        => FormStatusPromptResolver.ResolveOrFallback(
            contract,
            FormDialogPromptIds.StatusAddressingPrefix,
            FormStatusPromptResolver.ResolvePolitenessVariantPromptId(FormDialogPromptIds.StatusAddressingPrefix, politenessLevel),
            isoCode,
            politenessLevel);

    public static string FormatFormPosition(
        FormContract? contract,
        string isoCode,
        int currentFormIndex,
        int totalForms,
        PolitenessLevel politenessLevel)
        => FormStatusPromptResolver.ResolveOrFallback(
            contract,
            FormDialogPromptIds.StatusFormPosition,
            isoCode,
            politenessLevel,
            new Dictionary<string, string?>
            {
                [FormPromptTemplateParameterNames.Current] = currentFormIndex.ToString(System.Globalization.CultureInfo.InvariantCulture),
                [FormPromptTemplateParameterNames.Total] = totalForms.ToString(System.Globalization.CultureInfo.InvariantCulture)
            });

    private static string FormatRequiredFieldsProgress(
        FormContract? contract,
        FormStatusSnapshot status,
        string isoCode,
        PolitenessLevel politenessLevel)
    {
        var requiredProgress = FormatCountedProgress(
            contract,
            status.Progress.RequiredFieldsOnly,
            FormDialogPromptIds.StatusProgressRequiredWithTotal,
            FormDialogPromptIds.StatusProgressRequiredNone,
            isoCode,
            politenessLevel);

        // Die Feldposition zählt alle Felder, dieser Fortschritt nur Pflichtfelder. Ein
        // zusätzlicher Hinweis auf vorhandene optionale Felder erklärt die unterschiedlichen
        // Gesamtzahlen hörbar. Ohne positive Differenz bleibt es bei der Pflichtfeldansage.
        var optionalCount = status.Progress.AllFields.Total - status.Progress.RequiredFieldsOnly.Total;
        if (optionalCount <= 0)
        {
            return requiredProgress;
        }

        var optionalHint = optionalCount == 1
            ? FormStatusPromptResolver.ResolveOrFallback(
                contract,
                FormDialogPromptIds.StatusProgressOptionalOne,
                isoCode,
                politenessLevel)
            : FormStatusPromptResolver.ResolveOrFallback(
                contract,
                FormDialogPromptIds.StatusProgressOptionalMany,
                isoCode,
                politenessLevel,
                new Dictionary<string, string?>
                {
                    [FormPromptTemplateParameterNames.Count] = optionalCount.ToString(System.Globalization.CultureInfo.InvariantCulture)
                });

        return $"{requiredProgress}. {optionalHint}";
    }

    private static string FormatCountedProgress(
        FormContract? contract,
        FormStatusProgressDimension progress,
        string withTotalPromptId,
        string noTotalPromptId,
        string isoCode,
        PolitenessLevel politenessLevel)
    {
        if (progress.Total > 0)
        {
            return FormStatusPromptResolver.ResolveOrFallback(
                contract,
                withTotalPromptId,
                isoCode,
                politenessLevel,
                new Dictionary<string, string?>
                {
                    [FormPromptTemplateParameterNames.Current] = progress.Completed.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    [FormPromptTemplateParameterNames.Total] = progress.Total.ToString(System.Globalization.CultureInfo.InvariantCulture)
                });
        }

        return FormStatusPromptResolver.ResolveOrFallback(
            contract,
            noTotalPromptId,
            isoCode,
            politenessLevel);
    }
}
