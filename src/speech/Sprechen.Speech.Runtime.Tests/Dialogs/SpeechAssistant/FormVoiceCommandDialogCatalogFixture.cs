using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandDialogCatalogFixture
{
    internal static FormsCatalog CreateOneFieldDefinitions()
        => CreateCatalogWithApplications([CreateOneFieldApplication()]);

    internal static ApplicationDescriptor CreateOneFieldApplication()
        => CreateGermanApplication("one-field", "Ein Feld", CreateGermanForm("one-field", "Ein Feld"));

    internal static FormsCatalog CreateCatalogForContract(FormContract contract)
    {
        ArgumentNullException.ThrowIfNull(contract);
        var defaultLanguage = contract.DefaultLanguage
            ?? contract.SupportedLanguages.FirstOrDefault()
            ?? "de";

        return CreateCatalogWithApplications(
        [
            new ApplicationDescriptor
            {
                ApplicationId = contract.ApplicationId,
                DisplayName = contract.DisplayName ?? new LocalizedText { ["de"] = contract.FormId },
                Description = contract.Description ?? new LocalizedText { ["de"] = contract.FormId },
                SupportedLanguages = contract.SupportedLanguages,
                DefaultLanguage = defaultLanguage,
                Forms =
                [
                    new FormDescriptor
                    {
                        FormId = contract.FormId,
                        DisplayName = contract.DisplayName ?? new LocalizedText { ["de"] = contract.FormId },
                        Description = contract.Description ?? new LocalizedText { ["de"] = contract.FormId },
                        LatestContractVersion = contract.ContractVersion,
                        AvailableContractVersions = [contract.ContractVersion]
                    }
                ]
            }
        ]);
    }

    internal static FormsCatalog CreateCatalogWithSettings(VoiceDialogSettings settings, params ApplicationDescriptor[] applications)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var catalog = CreateCatalogWithApplications(applications.ToList());
        catalog.VoiceDialogSettings = settings;
        return catalog;
    }

    internal static FormsCatalog CreateCatalogWithApplications(
        List<ApplicationDescriptor> applications,
        string? generatedAt = "2026-01-01T00:00:00Z")
        => new()
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            GeneratedAt = generatedAt,
            Applications = applications
        };

    internal static ApplicationDescriptor CreateGermanApplication(
        string applicationId,
        string title,
        params FormDescriptor[] forms)
        => new()
        {
            ApplicationId = applicationId,
            DisplayName = new LocalizedText { ["de"] = title },
            Description = new LocalizedText { ["de"] = title },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            Forms = forms.ToList()
        };

    internal static FormDescriptor CreateGermanForm(string formId, string title)
        => new()
        {
            FormId = FormId.From(formId),
            DisplayName = new LocalizedText { ["de"] = title },
            Description = new LocalizedText { ["de"] = title },
            LatestContractVersion = "1",
            AvailableContractVersions = ["1"]
        };
}
