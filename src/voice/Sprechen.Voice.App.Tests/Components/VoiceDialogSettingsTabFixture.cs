using Bunit;
using Moq;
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

    public static void AddCatalogAndDebugConsole(IServiceCollection services, IUserLanguageState? languageState = null)
    {
        AddPopulatedCatalog(services, languageState ?? new UserLanguageState());
        AddInMemoryDebugConsole(services);
    }

    public static InMemoryBrowserDebugConsole AddInMemoryDebugConsole(IServiceCollection services)
    {
        var browserDebugConsole = new InMemoryBrowserDebugConsole();
        services.AddSingleton<IBrowserDebugConsole>(browserDebugConsole);
        return browserDebugConsole;
    }

    public static InMemoryVoiceDialogSettingsOverrideStore AddInMemoryOverrideStore(IServiceCollection services)
    {
        var overrideStore = new InMemoryVoiceDialogSettingsOverrideStore();
        services.AddSingleton<IVoiceDialogSettingsOverrideStore>(overrideStore);
        return overrideStore;
    }

    public static Mock<IVoiceDialogSettingsOverrideStore> CreateOverrideStoreMock(
        IReadOnlyDictionary<string, bool> applicationOverrides)
    {
        var overrideStore = new Mock<IVoiceDialogSettingsOverrideStore>();
        overrideStore.Setup(store => store.GetDeviceAllowBargeInOverrideAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.FromResult<bool?>(null));
        overrideStore.Setup(store => store.GetApplicationAllowBargeInOverridesAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.FromResult(applicationOverrides));
        return overrideStore;
    }

    public static IRenderedComponent<VoiceDialogSettingsTab> RenderLoaded(BunitContext context)
    {
        var cut = context.Render<VoiceDialogSettingsTab>();
        cut.WaitForAssertion(() =>
        {
            Assert.DoesNotContain("Loading.", cut.Markup, StringComparison.Ordinal);
        });
        return cut;
    }

    public static (IRenderedComponent<VoiceDialogSettingsTab> Component, InMemoryVoiceDialogSettingsOverrideStore Store)
        RenderWithInMemoryOverrides(BunitContext context)
    {
        AddCatalogAndDebugConsole(context.Services);
        var overrideStore = AddInMemoryOverrideStore(context.Services);
        var cut = RenderLoaded(context);
        return (cut, overrideStore);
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
