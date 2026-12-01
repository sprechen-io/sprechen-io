using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormContractTestValues;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class ShortFormDialogTestData
{
    internal static FormsCatalog CreateFormsCatalog()
        => CreateCatalogWithApplications(
            [CreateGermanApplication("short-form", "Kurzformular", CreateGermanForm("short-form", "Kurzformular"))]);

    internal static FormContract CreateShortFormContract()
    {
        var contract = CreateGermanContract("short-form", "short-form", "Kurzformular", "contact");
        contract.Variables =
        [
            CreateStringVariable("firstName"),
            CreateStringVariable("lastName"),
            CreateStringVariable("email"),
            CreateStringVariable("emailConfirm")
        ];
        contract.Fields =
        [
            GermanFormTestBuilder.CreateField("firstName", "firstName", "Vorname"),
            GermanFormTestBuilder.CreateField("lastName", "lastName", "Nachname"),
            GermanFormTestBuilder.CreateField("email", "email", "E-Mail"),
            GermanFormTestBuilder.CreateField("emailConfirm", "emailConfirm", "E-Mail wiederholen")
        ];
        contract.FieldGroups =
        [
            GermanFormTestBuilder.CreateGroup(
                "contact", "Kontakt", "firstName", "lastName", "email", "emailConfirm")
        ];
        return contract;
    }
}
