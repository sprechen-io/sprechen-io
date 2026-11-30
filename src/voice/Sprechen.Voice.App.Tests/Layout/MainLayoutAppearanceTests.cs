using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Voice.App.Layout;
using Sprechen.Voice.App.Tests.TestDoubles;

namespace Sprechen.Voice.App.Tests.Layout;

[Collection(nameof(MainLayoutShellTests))]
public sealed class MainLayoutAppearanceTests : TestContext
{
    public MainLayoutAppearanceTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void RendersAppearanceSwitchInDrawer_LocalizedUnderGerman()
    {
        var languageState = new UserLanguageState();
        languageState.SetSelectedIsoCode("de");

        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        Services.AddSpeechInteractionSignals(messageBus);
        Services.AddSingleton<IUserLanguageState>(languageState);
        Services.AddSingleton(Mock.Of<IEarconPlayer>());
        Services.AddSingleton(Mock.Of<IThemeSettings>());
        Services.AddSingleton(Mock.Of<ITextToSpeechPlayer>());
        Services.AddSingleton(Mock.Of<IBootStatusBrowserBridge>());

        var cut = Render<LayoutView>(parameters => parameters
            .Add(p => p.Layout, typeof(MainLayout))
            .Add<RenderFragment>(p => p.ChildContent, builder => builder.AddContent(0, "Body")));

        var switchMarkup = cut.Find("fieldset.theme-switch").OuterHtml;
        Assert.Contains("Erscheinungsbild", switchMarkup, StringComparison.Ordinal);
        Assert.Contains("Hell", switchMarkup, StringComparison.Ordinal);
        Assert.Contains("Dunkel", switchMarkup, StringComparison.Ordinal);
        Assert.NotNull(cut.Find("#nav-theme-option-system"));
        Assert.NotNull(cut.Find("#nav-theme-option-light"));
        Assert.NotNull(cut.Find("#nav-theme-option-dark"));
    }

    [Fact]
    public void WhenDarkChosenInDrawer_PersistsDarkThemeMode()
    {
        var themeSettings = new Mock<IThemeSettings>();
        themeSettings
            .Setup(settings => settings.GetAsync(It.IsAny<CancellationToken>()))
            .Returns(new ValueTask<ThemeMode>(ThemeMode.System));
        ThemeMode? persisted = null;
        themeSettings
            .Setup(settings => settings.SetAsync(It.IsAny<ThemeMode>(), It.IsAny<CancellationToken>()))
            .Callback<ThemeMode, CancellationToken>((mode, _) => persisted = mode)
            .Returns(ValueTask.CompletedTask);

        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        Services.AddSpeechInteractionSignals(messageBus);
        Services.AddSingleton<IUserLanguageState>(new UserLanguageState());
        Services.AddSingleton(Mock.Of<IEarconPlayer>());
        Services.AddSingleton(themeSettings.Object);
        Services.AddSingleton(Mock.Of<ITextToSpeechPlayer>());
        Services.AddSingleton(Mock.Of<IBootStatusBrowserBridge>());

        var cut = Render<LayoutView>(parameters => parameters
            .Add(p => p.Layout, typeof(MainLayout))
            .Add<RenderFragment>(p => p.ChildContent, builder => builder.AddContent(0, "Body")));

        cut.Find("#nav-theme-option-dark").Change(true);

        cut.WaitForAssertion(() => Assert.Equal(ThemeMode.Dark, persisted));
    }
}
