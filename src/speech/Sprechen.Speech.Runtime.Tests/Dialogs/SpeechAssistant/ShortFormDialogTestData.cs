using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormContractTestValues;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class ShortFormDialogTestData
{
    internal static FormsCatalog CreateFormsCatalog()
    {
        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            GeneratedAt = "2026-01-01T00:00:00Z",
            Applications =
            [
                new ApplicationDescriptor
                {
                    ApplicationId = "short-form",
                    DisplayName = new LocalizedText { ["de"] = "Kurzformular" },
                    Description = new LocalizedText { ["de"] = "Kurzformular" },
                    SupportedLanguages = ["de"],
                    DefaultLanguage = "de",
                    Forms =
                    [
                        new FormDescriptor
                        {
                            FormId = FormId.From("short-form"),
                            DisplayName = new LocalizedText { ["de"] = "Kurzformular" },
                            Description = new LocalizedText { ["de"] = "Kurzformular" },
                            LatestContractVersion = "1",
                            AvailableContractVersions = ["1"]
                        }
                    ]
                }
            ]
        };
    }

    internal static FormContract CreateShortFormContract()
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "short-form",
            FormId = FormId.From("short-form"),
            DisplayName = new LocalizedText { ["de"] = "Kurzformular" },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("contact"),
            StrictLocalization = true,
            Variables =
            [
                CreateStringVariable("firstName"),
                CreateStringVariable("lastName"),
                CreateStringVariable("email"),
                CreateStringVariable("emailConfirm")
            ],
            Fields =
            [
                GermanFormTestBuilder.CreateField("firstName", "firstName", "Vorname"),
                GermanFormTestBuilder.CreateField("lastName", "lastName", "Nachname"),
                GermanFormTestBuilder.CreateField("email", "email", "E-Mail"),
                GermanFormTestBuilder.CreateField("emailConfirm", "emailConfirm", "E-Mail wiederholen")
            ],
            FieldGroups =
            [
                GermanFormTestBuilder.CreateGroup(
                    "contact", "Kontakt", "firstName", "lastName", "email", "emailConfirm")
            ]
        };
    }
}
