using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Voice.App.Layout;
using Sprechen.Voice.App.Tests.TestDoubles;

namespace Sprechen.Voice.App.Tests.Layout;

internal static class MainLayoutTestRenderer
{
    internal static IRenderedComponent<LayoutView> RenderMainLayout(
        this BunitContext context,
        UserLanguageState? languageState = null,
        Mock<IThemeSettings>? themeSettings = null,
        Mock<IBootStatusBrowserBridge>? bootStatus = null)
    {
        var messageBus = new ClientMessageBus(NullLogger<ClientMessageBus>.Instance);
        context.Services.AddSpeechInteractionSignals(messageBus);
        context.Services.AddSingleton<IUserLanguageState>(languageState ?? new UserLanguageState());
        context.Services.AddSingleton(Mock.Of<IEarconPlayer>());
        context.Services.AddSingleton(themeSettings?.Object ?? Mock.Of<IThemeSettings>());
        context.Services.AddSingleton(Mock.Of<ITextToSpeechPlayer>());
        context.Services.AddSingleton(bootStatus?.Object ?? Mock.Of<IBootStatusBrowserBridge>());

        return context.Render<LayoutView>(parameters => parameters
            .Add(p => p.Layout, typeof(MainLayout))
            .Add<RenderFragment>(p => p.ChildContent, builder => builder.AddContent(0, "Body")));
    }
}
