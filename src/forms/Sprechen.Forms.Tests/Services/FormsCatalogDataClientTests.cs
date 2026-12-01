using Sprechen.Contracts.ApiClient;
using Sprechen.Forms.Services;
using Sprechen.Forms.Tests.TestDoubles;
using Sprechen.Tests.TestDoubles;
using Xunit;
using static Sprechen.Tests.TestDoubles.CatalogSelectionTestData;
using static Sprechen.Tests.TestDoubles.ContractsApiClientTestFixture;

namespace Sprechen.Forms.Tests.Services;

public sealed class FormsCatalogDataClientTests
{
    [Fact]
    public async Task GetFormsCatalogAsync_WhenCalledTwice_RefreshesPointerAndCachesReferencedArtifacts()
    {
        var document = CreateCatalogDocument(includeSampleTag: true);
        var selectionDialog = CreateSelectionDialog();
        var profile = CreateApplicationSelectionDialogProfile();
        var calls = 0;
        var selectionCalls = 0;
        var profileCalls = 0;

        var handler = DelegateContractsHttpMessageHandler.ForFormsCatalog(
            _ =>
            {
                calls++;
                return Task.FromResult<Stream>(SerializeToStream(document));
            },
            (_, _, _) =>
            {
                selectionCalls++;
                return Task.FromResult<Stream>(SerializeToStream(selectionDialog));
            },
            (_, _, _) =>
            {
                profileCalls++;
                return Task.FromResult<Stream>(SerializeToStream(profile));
            });

        using var fixture = new ContractsApiClientTestFixture(handler);
        var client = new FormsCatalogDataClient(fixture.GetClient<FormsCatalogTypedClient>());

        var first = await client.GetFormsCatalogAsync(CancellationToken.None);
        var second = await client.GetFormsCatalogAsync(CancellationToken.None);

        Assert.NotSame(first, second);
        Assert.Equal(2, calls);
        Assert.Equal(1, selectionCalls);
        Assert.Equal(1, profileCalls);
        Assert.Equal("sample.checkout", first.Applications.Single().ApplicationId);
        Assert.Equal(3, first.VoiceDialogSettings?.MaxRetries);
        Assert.NotNull(first.SelectionDialog);
        Assert.NotEmpty(first.SelectionDialog.Prompts);
        Assert.NotEmpty(first.SelectionDialog.Intents);
        Assert.NotEmpty(first.SelectionDialog.NumberWords);
    }
}
