using Microsoft.Extensions.Logging.Abstractions;
using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandContextLoaderTestData;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandContextLoaderTests
{
    [Fact]
    public async Task LoadAsync_WhenLanguageInvalid_ReturnsAbandoned()
    {
        var catalogClient = new FixedFormsCatalogDataClient(CreateCatalog());
        var contractClient = new FixedMdaFormContractDataClient(CreateContractWithField());
        var loader = CreateLoader(
            catalogClient,
            contractClient,
            new UserLanguageState(),
            CreateOverrideStore(deviceAllowBargeInOverride: null, applicationAllowBargeInOverride: null));

        var initialValues = ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase)
            .Add("x", "1");

        var result = await loader.LoadAsync(
            "invalid",
            " app ",
            " form ",
            SpeechAssistantApplicationSessionState.Empty,
            initialValues,
            CancellationToken.None);

        Assert.Null(result.Context);
        Assert.NotNull(result.AbandonedResult);
        Assert.True(result.AbandonedResult!.WasAbandoned);
        Assert.Equal("app", result.AbandonedResult.ApplicationId);
        Assert.Equal("form", result.AbandonedResult.FormId);
    }

    [Fact]
    public async Task LoadAsync_WhenContractMissingFields_ReturnsAbandoned()
    {
        var catalogClient = new FixedFormsCatalogDataClient(CreateCatalog());
        var contractClient = new FixedMdaFormContractDataClient(CreateEmptyContract());
        var loader = CreateLoader(
            catalogClient,
            contractClient,
            new UserLanguageState(),
            CreateOverrideStore(deviceAllowBargeInOverride: null, applicationAllowBargeInOverride: null));

        var result = await loader.LoadAsync(
            "de",
            "app",
            "form",
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.Null(result.Context);
        Assert.NotNull(result.AbandonedResult);
        Assert.True(result.AbandonedResult!.WasAbandoned);
    }

    [Fact]
    public async Task LoadAsync_WhenWakeWordsAreAvailable_PopulatesContextWakeWordActivationForms()
    {
        var catalogClient = new FixedFormsCatalogDataClient(CreateCatalog());
        var contractClient = new FixedMdaFormContractDataClient(CreateContractWithField());
        var loader = new FormVoiceCommandContextLoader(
            new FormVoiceCommandCatalogSnapshotLoader(
                catalogClient,
                CreateOverrideStore(deviceAllowBargeInOverride: null, applicationAllowBargeInOverride: null),
                NullLogger<FormVoiceCommandCatalogSnapshotLoader>.Instance),
            new FormVoiceCommandContractLoader(
                contractClient,
                NullLogger<FormVoiceCommandContractLoader>.Instance),
            new SharedVariableResolver(),
            new UserLanguageState(),
            new FixedWakeWordProvider(["Okay"]));

        var result = await loader.LoadAsync(
            "de",
            "app",
            "form",
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.NotNull(result.Context);
        Assert.Equal(["Okay"], result.Context!.WakeWordActivationForms.ToArray());
    }

    private static FormContract CreateEmptyContract()
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("form"),
            DisplayName = new LocalizedText { ["de"] = "Form" },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Fields = [],
            FieldGroups = []
        };
    }
}
