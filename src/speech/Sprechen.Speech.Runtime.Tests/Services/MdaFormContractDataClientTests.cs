using Microsoft.Extensions.DependencyInjection;
using Sprechen.Contracts.ApiClient;
using Sprechen.Speech.Runtime.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Services;

public sealed class MdaFormContractDataClientTests
{
    [Fact]
    public async Task GetFormContractAsync_WhenInputsContainWhitespace_UsesNormalizedCacheKeyAndCallsApisOnce()
    {
        var handler = new MappedContractsHttpMessageHandler();
        var responses = MdaFormContractResponses.Register(handler, "1.0.0");

        using var provider = CreateContractsApiClientProvider(handler);
        using var scope = provider.CreateScope();
        var client = new MdaFormContractDataClient(scope.ServiceProvider.GetRequiredService<MdaFormContractTypedClient>());

        var first = await client.GetFormContractAsync(" app ", " form ", " 1.0.0 ", CancellationToken.None);
        var second = await client.GetFormContractAsync("app", "form", "1.0.0", CancellationToken.None);

        Assert.Same(first, second);
        Assert.Equal("app", first.ApplicationId);
        Assert.Equal("form", first.FormId);
        Assert.Equal("1.0.0", first.ContractVersion);
        Assert.Equal(responses.FieldDefinitionId, first.Fields.Single().FieldDefinitionId);
        Assert.Equal("value", first.Variables.Single().Name);

        Assert.Equal(1, handler.GetCallCount(responses.ContractPath));
        Assert.Equal(1, handler.GetCallCount(responses.FieldCatalogPath));
        Assert.Equal(1, handler.GetCallCount(responses.VariableCatalogPath));
    }

    [Fact]
    public async Task GetFormContractAsync_WhenDifferentVersions_UsesSeparateCaches()
    {
        var handler = new MappedContractsHttpMessageHandler();
        var responsesV1 = MdaFormContractResponses.Register(handler, "1.0.0");
        var responsesV2 = MdaFormContractResponses.Register(handler, "2.0.0");

        using var provider = CreateContractsApiClientProvider(handler);
        using var scope = provider.CreateScope();
        var client = new MdaFormContractDataClient(scope.ServiceProvider.GetRequiredService<MdaFormContractTypedClient>());

        var first = await client.GetFormContractAsync("app", "form", "1.0.0", CancellationToken.None);
        var second = await client.GetFormContractAsync("app", "form", "2.0.0", CancellationToken.None);

        Assert.NotSame(first, second);
        Assert.Equal("1.0.0", first.ContractVersion);
        Assert.Equal("2.0.0", second.ContractVersion);

        Assert.Equal(1, handler.GetCallCount(responsesV1.ContractPath));
        Assert.Equal(1, handler.GetCallCount(responsesV1.FieldCatalogPath));
        Assert.Equal(1, handler.GetCallCount(responsesV1.VariableCatalogPath));
        Assert.Equal(1, handler.GetCallCount(responsesV2.ContractPath));
        Assert.Equal(1, handler.GetCallCount(responsesV2.FieldCatalogPath));
        Assert.Equal(1, handler.GetCallCount(responsesV2.VariableCatalogPath));
    }

    [Fact]
    public async Task GetFormContractAsync_WhenDocumentReferencesFormVoiceProfile_LoadsAndResolvesProfile()
    {
        var handler = new MappedContractsHttpMessageHandler();
        MdaFormContractResponses.RegisterWithVoiceProfile(handler);

        using var provider = CreateContractsApiClientProvider(handler);
        using var scope = provider.CreateScope();
        var client = new MdaFormContractDataClient(scope.ServiceProvider.GetRequiredService<MdaFormContractTypedClient>());

        var contract = await client.GetFormContractAsync("app", "form", "1.0.0", CancellationToken.None);

        Assert.NotNull(contract.Projections?.Voice?.FormVoiceProfile);
        Assert.Equal("app.form.voice.default", contract.Projections!.Voice!.FormVoiceProfile!.FormVoiceProfileId);
        Assert.True(contract.Projections.Voice.FormVoiceProfile.AllowBargeIn);
        Assert.Equal(7000, contract.Projections.Voice.FormVoiceProfile.NoInputTimeoutMs);
        Assert.Equal(1.2, contract.Projections.Voice.FormVoiceProfile.SpeechRate);

        Assert.Equal(1, handler.GetCallCount(MdaFormContractResponses.VoiceProfilePath));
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
