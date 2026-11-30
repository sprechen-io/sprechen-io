using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Voice.App.Layout;
using Sprechen.Voice.App.Tests.TestDoubles;

namespace Sprechen.Voice.App.Tests.Layout;

[Collection(nameof(MainLayoutShellTests))]
public sealed class MainLayoutDrawerTests : TestContext
{
    public MainLayoutDrawerTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<LayoutView> RenderLayout()
    {
        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        Services.AddSpeechInteractionSignals(messageBus);
        Services.AddSingleton<IUserLanguageState>(new UserLanguageState());
        Services.AddSingleton(Mock.Of<IEarconPlayer>());
        Services.AddSingleton(Mock.Of<IThemeSettings>());
        Services.AddSingleton(Mock.Of<ITextToSpeechPlayer>());
        Services.AddSingleton(Mock.Of<IBootStatusBrowserBridge>());

        return Render<LayoutView>(parameters => parameters
            .Add(p => p.Layout, typeof(MainLayout))
            .Add<RenderFragment>(p => p.ChildContent, builder => builder.AddContent(0, "Body")));
    }

    [Fact]
    public void WhenNavigationOpensAndUrlChanges_ClosesDrawer()
    {
        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        Services.AddSpeechInteractionSignals(messageBus);
        Services.AddSingleton<IUserLanguageState>(new UserLanguageState());
        Services.AddSingleton(Mock.Of<IEarconPlayer>());
        Services.AddSingleton(Mock.Of<IThemeSettings>());
        Services.AddSingleton(Mock.Of<ITextToSpeechPlayer>());
        Services.AddSingleton(Mock.Of<IBootStatusBrowserBridge>());

        var cut = Render<LayoutView>(parameters => parameters
            .Add(p => p.Layout, typeof(MainLayout))
            .Add<RenderFragment>(p => p.ChildContent, builder => builder.AddContent(0, "Body")));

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
        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        Services.AddSpeechInteractionSignals(messageBus);
        Services.AddSingleton<IUserLanguageState>(new UserLanguageState());
        Services.AddSingleton(Mock.Of<IEarconPlayer>());
        Services.AddSingleton(Mock.Of<IThemeSettings>());
        Services.AddSingleton(Mock.Of<ITextToSpeechPlayer>());
        Services.AddSingleton(Mock.Of<IBootStatusBrowserBridge>());

        var cut = Render<LayoutView>(parameters => parameters
            .Add(p => p.Layout, typeof(MainLayout))
            .Add<RenderFragment>(p => p.ChildContent, builder => builder.AddContent(0, "Body")));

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
        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        Services.AddSpeechInteractionSignals(messageBus);
        Services.AddSingleton<IUserLanguageState>(new UserLanguageState());
        Services.AddSingleton(Mock.Of<IEarconPlayer>());
        Services.AddSingleton(Mock.Of<IThemeSettings>());
        Services.AddSingleton(Mock.Of<ITextToSpeechPlayer>());
        Services.AddSingleton(Mock.Of<IBootStatusBrowserBridge>());

        var cut = Render<LayoutView>(parameters => parameters
            .Add(p => p.Layout, typeof(MainLayout))
            .Add<RenderFragment>(p => p.ChildContent, builder => builder.AddContent(0, "Body")));

        cut.Find("button.nav-open-button").Click();

        cut.WaitForAssertion(() => Assert.Contains("show", cut.Find("#nav-drawer").ClassList, StringComparer.OrdinalIgnoreCase));

        cut.Find("button.nav-close-button").Click();

        cut.WaitForAssertion(() => Assert.DoesNotContain("show", cut.Find("#nav-drawer").ClassList, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public void WhenDrawerOpen_KeepsOpenButtonInDomHiddenWithAriaExpandedTrue()
    {
        var cut = RenderLayout();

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
        var cut = RenderLayout();

        cut.Find("button.nav-open-button").Click();

        cut.WaitForAssertion(() => Assert.Contains("show", cut.Find("#nav-drawer").ClassList, StringComparer.OrdinalIgnoreCase));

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
        var cut = RenderLayout();

        cut.Find("button.nav-open-button").Click();

        cut.WaitForAssertion(() => Assert.Contains("show", cut.Find("#nav-drawer").ClassList, StringComparer.OrdinalIgnoreCase));

        cut.Find("#nav-drawer").KeyDown(new KeyboardEventArgs { Key = "Enter" });

        cut.WaitForAssertion(() => Assert.Contains("show", cut.Find("#nav-drawer").ClassList, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public void WhenDrawerOpenAndBackdropClicked_ClosesDrawer()
    {
        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        Services.AddSpeechInteractionSignals(messageBus);
        Services.AddSingleton<IUserLanguageState>(new UserLanguageState());
        Services.AddSingleton(Mock.Of<IEarconPlayer>());
        Services.AddSingleton(Mock.Of<IThemeSettings>());
        Services.AddSingleton(Mock.Of<ITextToSpeechPlayer>());
        Services.AddSingleton(Mock.Of<IBootStatusBrowserBridge>());

        var cut = Render<LayoutView>(parameters => parameters
            .Add(p => p.Layout, typeof(MainLayout))
            .Add<RenderFragment>(p => p.ChildContent, builder => builder.AddContent(0, "Body")));

        cut.Find("button.nav-open-button").Click();

        cut.WaitForAssertion(() => Assert.Contains("show", cut.Find("#nav-drawer").ClassList, StringComparer.OrdinalIgnoreCase));

        cut.Find("div.nav-backdrop").Click();

        cut.WaitForAssertion(() => Assert.DoesNotContain("show", cut.Find("#nav-drawer").ClassList, StringComparer.OrdinalIgnoreCase));
    }
}
