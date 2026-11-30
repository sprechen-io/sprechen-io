using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Web.SpeechComponents;
using Sprechen.Voice.App.Tests.TestDoubles;

namespace Sprechen.Voice.App.Tests.Components;

internal static class VoiceDialogSettingsTabFixture
{
    public static void AddPopulatedCatalog(IServiceCollection services, IUserLanguageState languageState)
    {
        services.AddSingleton<IUserLanguageState>(languageState);
        services.AddSingleton<IFormsCatalogDataClient>(new FixedFormsCatalogDataClient(CreateCatalog()));
    }

    private static FormsCatalog CreateCatalog()
    {
        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            VoiceDialogSettings = new VoiceDialogSettings { AllowBargeIn = false },
            Applications =
            [
                new ApplicationDescriptor
                {
                    ApplicationId = "demo.true",
                    DisplayName = new LocalizedText
                    {
                        ["en"] = "Travel assistant",
                        ["de"] = "Reiseassistent"
                    },
                    SupportedLanguages = ["en", "de"],
                    DefaultLanguage = "en",
                    VoiceDialogSettings = new VoiceDialogSettings { AllowBargeIn = true }
                },
                new ApplicationDescriptor
                {
                    ApplicationId = "demo.false",
                    DisplayName = new LocalizedText
                    {
                        ["en"] = "Passenger survey",
                        ["de"] = "Passagierbefragung"
                    },
                    SupportedLanguages = ["en", "de"],
                    DefaultLanguage = "en"
                }
            ]
        };
    }
}
