using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Sprechen.Contracts.ApiClient;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Tests.TestDoubles.CatalogSelectionTestData;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class FormsCatalogDataClientTests
{
    [Fact]
    public async Task GetFormsCatalogAsync_WhenCalledMultipleTimes_RefreshesPointerAndCachesImmutableArtifacts()
    {
        var document = CreateCatalogDocument(includeSampleTag: false);
        var selectionDialog = CreateSelectionDialog();
        var profile = CreateApplicationSelectionDialogProfile();

        var handler = new MappedContractsHttpMessageHandler();
        handler.Add("/contracts/forms-catalog", () => SerializeToStream(document));
        handler.Add(
            $"/contracts/application-selection-dialogs/{document.SelectionDialog.SelectionDialogId}/{document.SelectionDialog.ModelVersion}",
            () => SerializeToStream(selectionDialog));
        handler.Add(
            $"/contracts/application-selection-dialog-profiles/{document.SelectionDialogProfile!.ProfileId}/{document.SelectionDialogProfile.ProfileVersion}",
            () => SerializeToStream(profile));

        using var provider = CreateContractsApiClientProvider(handler);
        using var scope = provider.CreateScope();
        var client = new FormsCatalogDataClient(scope.ServiceProvider.GetRequiredService<FormsCatalogTypedClient>());

        var first = await client.GetFormsCatalogAsync(CancellationToken.None);
        var second = await client.GetFormsCatalogAsync(CancellationToken.None);

        Assert.NotSame(first, second);
        Assert.Equal("1", first.SchemaVersion);
        Assert.Equal("1", first.CatalogVersion);
        Assert.Equal("sample.checkout", first.Applications.Single().ApplicationId);
        Assert.Equal(3, first.VoiceDialogSettings?.MaxRetries);

        Assert.Equal(2, handler.GetCallCount("/contracts/forms-catalog"));
        Assert.Equal(
            1,
            handler.GetCallCount($"/contracts/application-selection-dialogs/{document.SelectionDialog.SelectionDialogId}/{document.SelectionDialog.ModelVersion}"));
        Assert.Equal(
            1,
            handler.GetCallCount($"/contracts/application-selection-dialog-profiles/{document.SelectionDialogProfile!.ProfileId}/{document.SelectionDialogProfile.ProfileVersion}"));
    }

    private static MemoryStream SerializeToStream<T>(T value)
    {
        return new MemoryStream(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value)));
    }

    private static ServiceProvider CreateContractsApiClientProvider(HttpMessageHandler handler)
    {
        var services = new ServiceCollection();
        services.AddContractsApiClient(
            "ContractsHttp",
            (_, httpClient) => httpClient.BaseAddress = new Uri("https://contracts.test", UriKind.Absolute));
        services
            .AddHttpClient("ContractsHttp")
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        return services.BuildServiceProvider(validateScopes: true);
    }
}
