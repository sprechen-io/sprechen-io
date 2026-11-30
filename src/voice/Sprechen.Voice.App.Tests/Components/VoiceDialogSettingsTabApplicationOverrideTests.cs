using Bunit;
using Moq;
using Sprechen.Web.SpeechComponents;
using Sprechen.Voice.App.Tests.TestDoubles;

namespace Sprechen.Voice.App.Tests.Components;

[Collection(nameof(VoiceDialogSettingsTabTests))]
public sealed class VoiceDialogSettingsTabApplicationOverrideTests : TestContext
{
    [Fact]
    public void ApplicationOverride_WhenChanged_PersistsOverride()
    {
        VoiceDialogSettingsTabFixture.AddCatalogAndDebugConsole(Services, new UserLanguageState());
        var overrideStore = VoiceDialogSettingsTabFixture.AddInMemoryOverrideStore(Services);

        var cut = Render<VoiceDialogSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.DoesNotContain("Loading.", cut.Markup, StringComparison.Ordinal);
        });

        cut.Find("select[data-application-id='demo.false']").Change("true");

        cut.WaitForAssertion(() =>
        {
            Assert.True(overrideStore.ApplicationAllowBargeInOverrides["demo.false"]);
        });
    }

    [Fact]
    public async Task ApplicationOverride_WhenCleared_RemovesStoredOverride()
    {
        VoiceDialogSettingsTabFixture.AddCatalogAndDebugConsole(Services, new UserLanguageState());
        var overrideStore = new InMemoryVoiceDialogSettingsOverrideStore();
        await overrideStore.SetApplicationAllowBargeInOverrideAsync("demo.true", false, CancellationToken.None);
        Services.AddSingleton<IVoiceDialogSettingsOverrideStore>(overrideStore);

        var cut = Render<VoiceDialogSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("false", cut.Find("select[data-application-id='demo.true']").GetAttribute("value"));
        });

        cut.Find("select[data-application-id='demo.true']").Change(string.Empty);

        cut.WaitForAssertion(() =>
        {
            Assert.DoesNotContain("demo.true", overrideStore.ApplicationAllowBargeInOverrides.Keys);
        });
    }

    [Fact]
    public void ApplicationOverride_WhenPersistFails_RevertsSelectionAndShowsWarning()
    {
        VoiceDialogSettingsTabFixture.AddCatalogAndDebugConsole(Services, new UserLanguageState());
        RegisterFailingApplicationOverrideStore(
            "demo.false",
            new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
            {
                ["demo.false"] = false
            });

        var cut = Render<VoiceDialogSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("false", cut.Find("select[data-application-id='demo.false']").GetAttribute("value"));
        });

        cut.Find("select[data-application-id='demo.false']").Change("true");

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("false", cut.Find("select[data-application-id='demo.false']").GetAttribute("value"));
            Assert.Contains("application override failed", cut.Find(".alert").TextContent, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void ApplicationOverride_WhenPersistFailsWithoutPreviousOverride_ClearsSelectionAndShowsWarning()
    {
        VoiceDialogSettingsTabFixture.AddCatalogAndDebugConsole(Services, new UserLanguageState());
        RegisterFailingApplicationOverrideStore(
            "demo.true",
            new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase));

        var cut = Render<VoiceDialogSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(string.Empty, cut.Find("select[data-application-id='demo.true']").GetAttribute("value"));
        });

        cut.Find("select[data-application-id='demo.true']").Change("true");

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(string.Empty, cut.Find("select[data-application-id='demo.true']").GetAttribute("value"));
            Assert.Contains("application override failed", cut.Find(".alert").TextContent, StringComparison.Ordinal);
        });
    }

    private void RegisterFailingApplicationOverrideStore(
        string applicationId,
        IReadOnlyDictionary<string, bool> applicationOverrides)
    {
        var overrideStore = VoiceDialogSettingsTabFixture.CreateOverrideStoreMock(applicationOverrides);
        overrideStore.Setup(store => store.SetApplicationAllowBargeInOverrideAsync(
                applicationId,
                true,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("application override failed"));
        Services.AddSingleton(overrideStore.Object);
    }
}
