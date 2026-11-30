using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace Sprechen.Voice.App.Tests.Layout;

[Collection(nameof(MainLayoutShellTests))]
public sealed class MainLayoutDrawerTests : TestContext
{
    public MainLayoutDrawerTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void WhenNavigationOpensAndUrlChanges_ClosesDrawer()
    {
        var cut = this.RenderMainLayout();

        cut.Find("button.nav-open-button").Click();

        cut.WaitForAssertion(() =>
        {
            var drawer = cut.Find("#nav-drawer");
            Assert.Contains("show", drawer.ClassList, StringComparer.OrdinalIgnoreCase);
        });

        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/language-tester");

        cut.WaitForAssertion(() =>
        {
            var drawer = cut.Find("#nav-drawer");
            Assert.DoesNotContain("show", drawer.ClassList, StringComparer.OrdinalIgnoreCase);
            Assert.NotNull(cut.Find("button.nav-open-button"));
        });
    }

    [Fact]
    public void WhenUrlChangesWithDrawerClosed_KeepsDrawerClosed()
    {
        var cut = this.RenderMainLayout();

        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/language-tester");

        cut.WaitForAssertion(() =>
        {
            Assert.DoesNotContain("show", cut.Find("#nav-drawer").ClassList, StringComparer.OrdinalIgnoreCase);
            Assert.NotNull(cut.Find("button.nav-open-button"));
        });
    }

    [Fact]
    public void WhenDrawerOpenAndCloseButtonClicked_ClosesDrawer()
    {
        var cut = this.RenderMainLayout();

        OpenDrawer(cut);

        cut.Find("button.nav-close-button").Click();

        cut.WaitForAssertion(() => Assert.DoesNotContain("show", cut.Find("#nav-drawer").ClassList, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public void WhenDrawerOpen_KeepsOpenButtonInDomHiddenWithAriaExpandedTrue()
    {
        var cut = this.RenderMainLayout();

        var openButton = cut.Find("button.nav-open-button");
        Assert.Equal("false", openButton.GetAttribute("aria-expanded"));
        Assert.DoesNotContain("is-hidden", openButton.ClassList);

        cut.Find("button.nav-open-button").Click();

        cut.WaitForAssertion(() =>
        {
            var open = cut.Find("button.nav-open-button");
            Assert.Equal("true", open.GetAttribute("aria-expanded"));
            Assert.Contains("is-hidden", open.ClassList);
            Assert.Contains("show", cut.Find("#nav-drawer").ClassList, StringComparer.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public void WhenDrawerOpenAndEscapePressed_ClosesDrawerAndRestoresOpenButton()
    {
        var cut = this.RenderMainLayout();

        OpenDrawer(cut);

        cut.Find("#nav-drawer").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        cut.WaitForAssertion(() =>
        {
            Assert.DoesNotContain("show", cut.Find("#nav-drawer").ClassList, StringComparer.OrdinalIgnoreCase);
            var open = cut.Find("button.nav-open-button");
            Assert.Equal("false", open.GetAttribute("aria-expanded"));
            Assert.DoesNotContain("is-hidden", open.ClassList);
        });
    }

    [Fact]
    public void WhenNonEscapeKeyPressedOnDrawer_KeepsDrawerOpen()
    {
        var cut = this.RenderMainLayout();

        OpenDrawer(cut);

        cut.Find("#nav-drawer").KeyDown(new KeyboardEventArgs { Key = "Enter" });

        cut.WaitForAssertion(() => Assert.Contains("show", cut.Find("#nav-drawer").ClassList, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public void WhenDrawerOpenAndBackdropClicked_ClosesDrawer()
    {
        var cut = this.RenderMainLayout();

        OpenDrawer(cut);

        cut.Find("div.nav-backdrop").Click();

        cut.WaitForAssertion(() => Assert.DoesNotContain("show", cut.Find("#nav-drawer").ClassList, StringComparer.OrdinalIgnoreCase));
    }

    private static void OpenDrawer(IRenderedComponent<LayoutView> cut)
    {
        cut.Find("button.nav-open-button").Click();

        cut.WaitForAssertion(() => Assert.Contains("show", cut.Find("#nav-drawer").ClassList, StringComparer.OrdinalIgnoreCase));
    }
}
