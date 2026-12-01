using Bunit;
using Moq;

namespace Sprechen.Voice.App.Tests.Layout;

[Collection(nameof(MainLayoutShellTests))]
public sealed class MainLayoutShellTests : TestContext
{
    public MainLayoutShellTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void WhenFirstRendered_MarksApplicationReadyToRemoveHostPlaceholder()
    {
        var bootStatus = new Mock<IBootStatusBrowserBridge>();
        _ = this.RenderMainLayout(bootStatus: bootStatus);

        bootStatus.Verify(b => b.MarkApplicationReadyAsync(), Times.Once);
    }

    [Fact]
    public void DoesNotRenderWasmOnlyBlazorErrorUiToast()
    {
        var cut = this.RenderMainLayout();

        Assert.DoesNotContain("blazor-error-ui", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("An unhandled error has occurred.", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void RendersLocalizedChrome_UnderGermanLanguageState_WithoutEnglishLiterals()
    {
        var languageState = new UserLanguageState();
        languageState.SetSelectedIsoCode("de");

        var cut = this.RenderMainLayout(languageState: languageState);

        Assert.Equal("Navigation öffnen", cut.Find("button.nav-open-button").GetAttribute("aria-label"));
        Assert.Equal("Navigation schließen", cut.Find("button.nav-close-button").GetAttribute("aria-label"));

        var navMarkup = cut.Markup;
        Assert.Contains("Startseite", navMarkup, StringComparison.Ordinal);
        Assert.Contains("Sprachtester", navMarkup, StringComparison.Ordinal);
        Assert.Contains("Einstellungen", navMarkup, StringComparison.Ordinal);

        Assert.DoesNotContain("Open navigation", navMarkup, StringComparison.Ordinal);
        Assert.DoesNotContain("Close navigation", navMarkup, StringComparison.Ordinal);
        Assert.DoesNotContain("Language Tester", navMarkup, StringComparison.Ordinal);
    }
}
