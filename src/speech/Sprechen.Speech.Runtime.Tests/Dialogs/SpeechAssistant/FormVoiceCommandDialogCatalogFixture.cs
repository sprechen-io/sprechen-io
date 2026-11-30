using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandDialogCatalogFixture
{
    internal static FormsCatalog CreateOneFieldDefinitions()
    {
        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            GeneratedAt = "2026-01-01T00:00:00Z",
            Applications = [CreateOneFieldApplication()]
        };
    }

    internal static ApplicationDescriptor CreateOneFieldApplication()
    {
        return new ApplicationDescriptor
        {
            ApplicationId = "one-field",
            DisplayName = new LocalizedText { ["de"] = "Ein Feld" },
            Description = new LocalizedText { ["de"] = "Ein Feld" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            Forms =
            [
                new FormDescriptor
                {
                    FormId = FormId.From("one-field"),
                    DisplayName = new LocalizedText { ["de"] = "Ein Feld" },
                    Description = new LocalizedText { ["de"] = "Ein Feld" },
                    LatestContractVersion = "1",
                    AvailableContractVersions = ["1"]
                }
            ]
        };
    }

    internal static FormsCatalog CreateCatalogForContract(FormContract contract)
    {
        ArgumentNullException.ThrowIfNull(contract);
        var defaultLanguage = contract.DefaultLanguage
            ?? contract.SupportedLanguages.FirstOrDefault()
            ?? "de";

        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            GeneratedAt = "2026-01-01T00:00:00Z",
            Applications =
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
            ]
        };
    }

    internal static FormsCatalog CreateCatalogWithSettings(VoiceDialogSettings settings, params ApplicationDescriptor[] applications)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            GeneratedAt = "2026-01-01T00:00:00Z",
            VoiceDialogSettings = settings,
            Applications = applications.ToList()
        };
    }
}
