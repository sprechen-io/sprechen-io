using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Sprechen.Contracts.ApiClient;
using Sprechen.Forms.Services;
using Sprechen.Forms.Tests.TestDoubles;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Fields;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormVoice;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Preflight;
using Xunit;
using static Sprechen.Forms.Tests.Services.MdaFormContractDataClientTestDocuments;

namespace Sprechen.Forms.Tests.Services;

public sealed class MdaFormContractDataClientTests
{
    [Fact]
    public async Task GetFormContractAsync_WhenCalledTwice_CachesResolvedContractAndReferencedCatalogs()
    {
        var contractDocument = CreateContractDocument(applicationId: "sample.profile", formId: "contact demo");
        var fieldCatalog = CreateFieldDefinitions(
            contractDocument,
            label: new LocalizedText { ["de"] = "E-Mail" });
        var variableCatalog = CreateVariableDefinitions(
            contractDocument,
            name: "email",
            valueTypeJson: """{"kind":"string","formatHint":"email"}""");

        var contractJson = JsonSerializer.Serialize(contractDocument);
        var fieldCatalogJson = JsonSerializer.Serialize(fieldCatalog);
        var variableCatalogJson = JsonSerializer.Serialize(variableCatalog);
        var formCalls = 0;
        var fieldCatalogCalls = 0;
        var variableCatalogCalls = 0;

        var handler = DelegateContractsHttpMessageHandler.ForFormContract(
            (_, _, _, _) =>
            {
                formCalls++;
                return Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(contractJson)));
            },
            (_, _, _) =>
            {
                fieldCatalogCalls++;
                return Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(fieldCatalogJson)));
            },
            (_, _, _) =>
            {
                variableCatalogCalls++;
                return Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(variableCatalogJson)));
            });

        using var provider = CreateContractsApiClientProvider(handler);
        using var scope = provider.CreateScope();
        var client = new MdaFormContractDataClient(scope.ServiceProvider.GetRequiredService<MdaFormContractTypedClient>());

        var first = await client.GetFormContractAsync("sample.profile", "contact demo", "1", CancellationToken.None);
        var second = await client.GetFormContractAsync("sample.profile", "contact demo", "1", CancellationToken.None);

        Assert.Same(first, second);
        Assert.Equal(1, formCalls);
        Assert.Equal(1, fieldCatalogCalls);
        Assert.Equal(1, variableCatalogCalls);
        Assert.Equal("email", first.Variables.Single().Name);
        Assert.Equal("email", first.Fields.Single().VariableId);
    }

    [Fact]
    public async Task GetFormContractAsync_WhenFieldDefinitionsStrictLocalizationMissing_ThrowsFormContractLoadFailedException()
    {
        var contractDocument = CreateStrictContractDocument(applicationId: "sample.profile", formId: "contact demo");
        var fieldCatalog = CreateFieldDefinitions(
            contractDocument,
            label: new LocalizedText { ["de"] = "Name" });
        var variableCatalog = CreateVariableDefinitions(
            contractDocument,
            name: "name",
            valueTypeJson: """{"kind":"string"}""",
            description: new LocalizedText { ["de"] = "Name", ["fr"] = "Nom" });

        var handler = DelegateContractsHttpMessageHandler.ForFormContract(
            (_, _, _, _) => Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(contractDocument)))),
            (_, _, _) => Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(fieldCatalog)))),
            (_, _, _) => Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(variableCatalog)))));

        using var provider = CreateContractsApiClientProvider(handler);
        using var scope = provider.CreateScope();
        var client = new MdaFormContractDataClient(scope.ServiceProvider.GetRequiredService<MdaFormContractTypedClient>());

        var exception = await Assert.ThrowsAsync<FormContractLoadFailedException>(
            () => client.GetFormContractAsync("sample.profile", "contact demo", "1", CancellationToken.None));

        Assert.Contains(PreflightCodes.ErrorLocalizationMissing, exception.Issues.Select(issue => issue.Code));
    }

    [Fact]
    public async Task GetFormContractAsync_WhenDocumentReferencesFormVoiceProfile_LoadsAndResolvesProfile()
    {
        var contractDocument = CreateContractDocument(applicationId: "sample.profile", formId: "contact demo");
        contractDocument.Projections = new ContractProjectionsDocument
        {
            Voice = new VoiceProjectionDocument
            {
                FormVoiceProfile = new FormVoiceProfileReference
                {
                    FormVoiceProfileId = "sample.form-voice.default",
                    ProfileVersion = "1"
                }
            }
        };

        var fieldCatalog = CreateFieldDefinitions(
            contractDocument,
            label: new LocalizedText { ["de"] = "E-Mail" });
        var variableCatalog = CreateVariableDefinitions(
            contractDocument,
            name: "email",
            valueTypeJson: """{"kind":"string","formatHint":"email"}""");
        var formVoiceProfile = new FormVoiceProfile
        {
            SchemaVersion = "1",
            ProfileVersion = "1",
            FormVoiceProfileId = "sample.form-voice.default",
            AllowBargeIn = false,
            SpeechRate = 1.0
        };

        var handler = DelegateContractsHttpMessageHandler.ForFormContract(
            (_, _, _, _) => Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(contractDocument)))),
            (_, _, _) => Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(fieldCatalog)))),
            (_, _, _) => Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(variableCatalog)))),
            (_, _, _) => Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(formVoiceProfile)))));

        using var provider = CreateContractsApiClientProvider(handler);
        using var scope = provider.CreateScope();
        var client = new MdaFormContractDataClient(scope.ServiceProvider.GetRequiredService<MdaFormContractTypedClient>());

        var contract = await client.GetFormContractAsync("sample.profile", "contact demo", "1", CancellationToken.None);

        Assert.NotNull(contract.Projections?.Voice?.FormVoiceProfile);
        Assert.Equal("sample.form-voice.default", contract.Projections!.Voice!.FormVoiceProfile!.FormVoiceProfileId);
        Assert.Equal(1.0, contract.Projections.Voice.FormVoiceProfile.SpeechRate);
        Assert.False(contract.Projections.Voice.FormVoiceProfile.AllowBargeIn.GetValueOrDefault());
    }

    [Fact]
    public async Task GetFormContractAsync_WhenPatternRegexInvalid_ThrowsFormContractLoadFailedException()
    {
        var contractDocument = CreateContractDocument(applicationId: "sample.profile", formId: "contact demo");
        contractDocument.Constraints =
        [
            new ConstraintDefinition
            {
                ConstraintId = "invalid-pattern",
                Target = new ConstraintTargetRef { Kind = "field", FieldId = FieldId.From("email") },
                Severity = ConstraintSeverity.Error,
                Code = "E_PATTERN_INVALID",
                Message = new LocalizedText { ["de"] = "Ungueltiges Muster." },
                Kind = ConstraintKind.Pattern,
                AdditionalProperties = new Dictionary<string, JsonElement>(StringComparer.Ordinal)
                {
                    ["pattern"] = ParseJsonElement("\"(\"")
                }
            }
        ];

        var fieldCatalog = CreateFieldDefinitions(
            contractDocument,
            label: new LocalizedText { ["de"] = "E-Mail" });
        var variableCatalog = CreateVariableDefinitions(
            contractDocument,
            name: "email",
            valueTypeJson: """{"kind":"string"}""");

        var handler = DelegateContractsHttpMessageHandler.ForFormContract(
            (_, _, _, _) => Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(contractDocument)))),
            (_, _, _) => Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(fieldCatalog)))),
            (_, _, _) => Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(variableCatalog)))));

        using var provider = CreateContractsApiClientProvider(handler);
        using var scope = provider.CreateScope();
        var client = new MdaFormContractDataClient(scope.ServiceProvider.GetRequiredService<MdaFormContractTypedClient>());

        var exception = await Assert.ThrowsAsync<FormContractLoadFailedException>(
            () => client.GetFormContractAsync("sample.profile", "contact demo", "1", CancellationToken.None));

        Assert.Contains(exception.Issues, issue =>
            issue.Code == PreflightCodes.ErrorSettingsInvalid
            && issue.Path == "$.constraints[0].pattern"
            && issue.Id == "invalid-pattern");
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
