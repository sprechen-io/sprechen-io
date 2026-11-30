using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormVoice;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Speech.Runtime.Tests.TestDoubles;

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

    internal static FormsCatalog CreateCatalog(
        VoiceDialogSettings? catalogVoiceDialogSettings = null,
        VoiceDialogSettings? applicationVoiceDialogSettings = null)
    {
        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            VoiceDialogSettings = catalogVoiceDialogSettings,
            Applications =
            [
                new ApplicationDescriptor
                {
                    ApplicationId = "app",
                    DisplayName = new LocalizedText { ["de"] = "App" },
                    Description = new LocalizedText { ["de"] = "App" },
                    SupportedLanguages = ["de"],
                    DefaultLanguage = "de",
                    VoiceDialogSettings = applicationVoiceDialogSettings,
                    Forms =
                    [
                        new FormDescriptor
                        {
                            FormId = FormId.From("form"),
                            DisplayName = new LocalizedText { ["de"] = "Form" },
                            Description = new LocalizedText { ["de"] = "Form" },
                            LatestContractVersion = "1",
                            AvailableContractVersions = ["1"]
                        }
                    ]
                }
            ]
        };
    }

    internal static FormContract CreateContractWithField()
        => CreateContractWithField(hints: null, formVoiceProfile: null);

    internal static FormContract CreateContractWithField(
        VoiceHintsDefinition? hints = null,
        FormVoiceProfile? formVoiceProfile = null)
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
            Projections = hints is null && formVoiceProfile is null
                ? null
                : new ContractProjections
                {
                    Voice = new VoiceProjection
                    {
                        Hints = hints,
                        FormVoiceProfile = formVoiceProfile
                    }
                },
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("name"),
                    VariableId = VariableId.From("name"),
                    Label = new LocalizedText { ["de"] = "Name" }
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("name") }]
                }
            ]
        };
    }
}
