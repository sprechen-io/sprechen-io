using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Voice.App.Layout;
using Sprechen.Voice.App.Tests.TestDoubles;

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
        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        Services.AddSpeechInteractionSignals(messageBus);
        Services.AddSingleton<IUserLanguageState>(new UserLanguageState());
        Services.AddSingleton(Mock.Of<IEarconPlayer>());
        Services.AddSingleton(Mock.Of<IThemeSettings>());
        Services.AddSingleton(Mock.Of<ITextToSpeechPlayer>());
        Services.AddSingleton(bootStatus.Object);

        _ = Render<LayoutView>(parameters => parameters
            .Add(p => p.Layout, typeof(MainLayout))
            .Add<RenderFragment>(p => p.ChildContent, builder => builder.AddContent(0, "Body")));

        bootStatus.Verify(b => b.MarkApplicationReadyAsync(), Times.Once);
    }

    [Fact]
    public void DoesNotRenderWasmOnlyBlazorErrorUiToast()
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

        Assert.DoesNotContain("blazor-error-ui", cut.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("An unhandled error has occurred.", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void RendersLocalizedChrome_UnderGermanLanguageState_WithoutEnglishLiterals()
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
