using AngleSharp.Dom;
using Bunit;
using Moq;

namespace Sprechen.Voice.App.Tests.Components;

[Collection(nameof(VoiceDialogSettingsTabTests))]
public sealed class VoiceDialogSettingsTabApplicationOverrideTests : TestContext
{
    [Fact]
    public void ApplicationOverride_WhenChanged_PersistsOverride()
    {
        var (cut, overrideStore) = VoiceDialogSettingsTabFixture.RenderWithInMemoryOverrides(this);

        FindApplicationOverride(cut, "demo.false").Change("true");

        cut.WaitForAssertion(() =>
        {
            Assert.True(overrideStore.ApplicationAllowBargeInOverrides["demo.false"]);
        });
    }

    [Fact]
    public async Task ApplicationOverride_WhenCleared_RemovesStoredOverride()
    {
        VoiceDialogSettingsTabFixture.AddCatalogAndDebugConsole(Services);
        var overrideStore = VoiceDialogSettingsTabFixture.AddInMemoryOverrideStore(Services);
        await overrideStore.SetApplicationAllowBargeInOverrideAsync("demo.true", false, CancellationToken.None);

        var cut = Render<VoiceDialogSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("false", FindApplicationOverride(cut, "demo.true").GetAttribute("value"));
        });

        FindApplicationOverride(cut, "demo.true").Change(string.Empty);

        cut.WaitForAssertion(() =>
        {
            Assert.DoesNotContain("demo.true", overrideStore.ApplicationAllowBargeInOverrides.Keys);
        });
    }

    [Fact]
    public void ApplicationOverride_WhenPersistFails_RevertsSelectionAndShowsWarning()
    {
        AssertFailedApplicationOverride(
            "demo.false",
            new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
            {
                ["demo.false"] = false
            },
            expectedSelection: "false");
    }

    [Fact]
    public void ApplicationOverride_WhenPersistFailsWithoutPreviousOverride_ClearsSelectionAndShowsWarning()
    {
        AssertFailedApplicationOverride(
            "demo.true",
            new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase),
            expectedSelection: string.Empty);
    }

    private void AssertFailedApplicationOverride(
        string applicationId,
        IReadOnlyDictionary<string, bool> applicationOverrides,
        string expectedSelection)
    {
        VoiceDialogSettingsTabFixture.AddCatalogAndDebugConsole(Services);
        RegisterFailingApplicationOverrideStore(applicationId, applicationOverrides);

        var cut = Render<VoiceDialogSettingsTab>();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(expectedSelection, FindApplicationOverride(cut, applicationId).GetAttribute("value"));
        });

        FindApplicationOverride(cut, applicationId).Change("true");

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(expectedSelection, FindApplicationOverride(cut, applicationId).GetAttribute("value"));
            Assert.Contains("application override failed", cut.Find(".alert").TextContent, StringComparison.Ordinal);
        });
    }

    private static IElement FindApplicationOverride(IRenderedComponent<VoiceDialogSettingsTab> cut, string applicationId)
    {
        return cut.Find($"select[data-application-id='{applicationId}']");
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
