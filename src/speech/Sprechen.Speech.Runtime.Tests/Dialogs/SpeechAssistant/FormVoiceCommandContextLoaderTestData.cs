using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormVoice;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using Sprechen.Speech.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormContractTestValues;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandContextLoaderTestData
{
    internal static IVoiceDialogSettingsOverrideStore CreateOverrideStore(
        bool? deviceAllowBargeInOverride,
        bool? applicationAllowBargeInOverride)
    {
        var store = new Mock<IVoiceDialogSettingsOverrideStore>(MockBehavior.Strict);
        store.Setup(s => s.GetDeviceAllowBargeInOverrideAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.FromResult(deviceAllowBargeInOverride));
        store.Setup(s => s.GetApplicationAllowBargeInOverrideAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.FromResult(applicationAllowBargeInOverride));
        store.Setup(s => s.GetDeviceAutoAdvanceAfterCommitOverrideAsync(It.IsAny<CancellationToken>()))
            .Returns(ValueTask.FromResult<bool?>(null));
        store.Setup(s => s.GetApplicationAutoAdvanceAfterCommitOverrideAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.FromResult<bool?>(null));

        return store.Object;
    }

    internal static FormVoiceCommandContextLoader CreateLoader(
        IFormsCatalogDataClient catalogClient,
        IMdaFormContractDataClient contractClient,
        IUserLanguageState userLanguageState,
        IVoiceDialogSettingsOverrideStore overrideStore)
    {
        ArgumentNullException.ThrowIfNull(catalogClient);
        ArgumentNullException.ThrowIfNull(contractClient);
        ArgumentNullException.ThrowIfNull(userLanguageState);
        ArgumentNullException.ThrowIfNull(overrideStore);

        return new FormVoiceCommandContextLoader(
            new FormVoiceCommandCatalogSnapshotLoader(
                catalogClient,
                overrideStore,
                NullLogger<FormVoiceCommandCatalogSnapshotLoader>.Instance),
            new FormVoiceCommandContractLoader(
                contractClient,
                NullLogger<FormVoiceCommandContractLoader>.Instance),
            new SharedVariableResolver(),
            userLanguageState,
            new FixedWakeWordProvider([]));
    }

    internal static Task<FormVoiceCommandContextLoadResult> LoadGermanFormAsync(
        FormVoiceCommandContextLoader loader)
        => loader.LoadAsync(
            "de",
            "app",
            "form",
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

    internal static Task<FormVoiceCommandContextLoadResult> LoadGermanFormAsync(
        FormsCatalog catalog,
        FormContract? contract = null,
        IUserLanguageState? userLanguageState = null,
        bool? deviceAllowBargeInOverride = null,
        bool? applicationAllowBargeInOverride = null)
    {
        var loader = CreateLoader(
            new FixedFormsCatalogDataClient(catalog),
            new FixedMdaFormContractDataClient(contract ?? CreateContractWithField()),
            userLanguageState ?? new UserLanguageState(),
            CreateOverrideStore(deviceAllowBargeInOverride, applicationAllowBargeInOverride));

        return LoadGermanFormAsync(loader);
    }

    internal static FormsCatalog CreateCatalog(
        VoiceDialogSettings? catalogVoiceDialogSettings = null,
        VoiceDialogSettings? applicationVoiceDialogSettings = null)
    {
        var application = CreateGermanApplication("app", "App", CreateGermanForm("form", "Form"));
        application.VoiceDialogSettings = applicationVoiceDialogSettings;

        var catalog = CreateCatalogWithApplications([application], generatedAt: null);
        catalog.VoiceDialogSettings = catalogVoiceDialogSettings;
        return catalog;
    }

    internal static FormContract CreateContractWithField()
        => CreateContractWithField(hints: null, formVoiceProfile: null);

    internal static FormContract CreateContractWithField(
        VoiceHintsDefinition? hints = null,
        FormVoiceProfile? formVoiceProfile = null)
    {
        var contract = CreateGermanSingleFieldContract(
            "app", "form", "Form", GermanFormTestBuilder.CreateField("name", "name", "Name"));
        contract.Projections = hints is null && formVoiceProfile is null
            ? null
            : new ContractProjections
            {
                Voice = new VoiceProjection
                {
                    Hints = hints,
                    FormVoiceProfile = formVoiceProfile
                }
            };
        return contract;
    }
}
