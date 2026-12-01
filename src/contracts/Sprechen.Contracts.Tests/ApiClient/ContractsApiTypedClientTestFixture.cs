using Sprechen.Contracts.ApiClient;

namespace Sprechen.Contracts.Tests.ApiClient;

internal sealed class ContractsApiTypedClientTestFixture : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly ContractsApiJsonStreamReader _jsonReader = new();
    private readonly ContractsApiPreflightFailureMapper _failureMapper = new();
    private readonly ContractsApiResourceCacheKeyFactory _cacheKeys = new();
    private readonly ContractsApiResourceStreamClient _resources;

    public ContractsApiTypedClientTestFixture(
        string selectionDialogModelVersion = EmbeddedContractsHttpMessageHandler.DefaultSelectionDialogModelVersion)
    {
        Handler = new EmbeddedContractsHttpMessageHandler(selectionDialogModelVersion);
        _httpClient = new HttpClient(Handler)
        {
            BaseAddress = new Uri("https://contracts.test", UriKind.Absolute)
        };
        _resources = new ContractsApiResourceStreamClient(
            new ContractsApiResourceRoutes(),
            new ContractsApiHttpStreamFetcher(_httpClient));
    }

    public EmbeddedContractsHttpMessageHandler Handler { get; }

    public FormsCatalogTypedClient CreateFormsCatalogClient() =>
        new(
            new FormsCatalogDocumentResourceClient(_resources, _jsonReader),
            new ApplicationSelectionDialogResourceClient(_resources, _jsonReader, _failureMapper, _cacheKeys),
            new ApplicationSelectionDialogProfileResourceClient(_resources, _jsonReader, _failureMapper, _cacheKeys),
            new FormsCatalogProfileReferenceCollector(),
            _failureMapper);

    public MdaFormContractTypedClient CreateFormContractClient() =>
        new(
            _cacheKeys,
            new FormContractDocumentResourceClient(_resources, _jsonReader),
            new FieldDefinitionsResourceClient(_resources, _jsonReader, _failureMapper, _cacheKeys),
            new VariableDefinitionsResourceClient(_resources, _jsonReader, _failureMapper, _cacheKeys),
            new FormVoiceProfileResourceClient(_resources, _jsonReader, _failureMapper, _cacheKeys),
            _failureMapper);

    public void Dispose() => _httpClient.Dispose();
}
