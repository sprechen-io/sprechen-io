using Bunit;
using Moq;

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

        var cut = this.RenderMainLayout(languageState: languageState);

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

        var cut = this.RenderMainLayout(themeSettings: themeSettings);

        cut.Find("#nav-theme-option-dark").Change(true);

        cut.WaitForAssertion(() => Assert.Equal(ThemeMode.Dark, persisted));
    }
}
