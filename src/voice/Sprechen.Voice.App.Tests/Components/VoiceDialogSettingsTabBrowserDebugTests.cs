using Bunit;
using Moq;
using Sprechen.Web.SpeechComponents;
using Sprechen.Voice.App.Tests.TestDoubles;

namespace Sprechen.Voice.App.Tests.Components;

[Collection(nameof(VoiceDialogSettingsTabTests))]
public sealed class VoiceDialogSettingsTabBrowserDebugTests : TestContext
{
    [Fact]
    public void BrowserDebug_WhenChanged_PersistsToggle()
    {
        VoiceDialogSettingsTabFixture.AddPopulatedCatalog(Services, new UserLanguageState());
        var browserDebugConsole = new InMemoryBrowserDebugConsole();
        Services.AddSingleton<IBrowserDebugConsole>(browserDebugConsole);
        Services.AddSingleton<IVoiceDialogSettingsOverrideStore>(new InMemoryVoiceDialogSettingsOverrideStore());

        var cut = Render<VoiceDialogSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.DoesNotContain("Loading.", cut.Markup, StringComparison.Ordinal);
        });

        cut.Find("#browser-debug-enabled").Change(true);

        cut.WaitForAssertion(() =>
        {
            Assert.True(browserDebugConsole.Enabled);
        });
    }

    [Fact]
    public void BrowserDebug_WhenPersistFails_RevertsToggleAndShowsWarning()
    {
        VoiceDialogSettingsTabFixture.AddPopulatedCatalog(Services, new UserLanguageState());
        var browserDebugConsole = new Mock<IBrowserDebugConsole>();
        browserDebugConsole.Setup(console => console.GetEnabledAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.FromResult(false));
        browserDebugConsole.Setup(console => console.SetEnabledAsync(true, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("browser debug failed"));
        Services.AddSingleton(browserDebugConsole.Object);
        Services.AddSingleton<IVoiceDialogSettingsOverrideStore>(new InMemoryVoiceDialogSettingsOverrideStore());

        var cut = Render<VoiceDialogSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.Null(cut.Find("#browser-debug-enabled").GetAttribute("checked"));
        });

        cut.Find("#browser-debug-enabled").Change(true);

        cut.WaitForAssertion(() =>
        {
            Assert.Null(cut.Find("#browser-debug-enabled").GetAttribute("checked"));
            Assert.Contains("browser debug failed", cut.Find(".alert").TextContent, StringComparison.Ordinal);
        });
    }
}
