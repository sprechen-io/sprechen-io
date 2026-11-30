using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormVoice;
using Sprechen.Speech.Runtime.Tests.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandContextLoaderTestData;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandContextVoiceSettingsTests
{
    [Fact]
    public async Task LoadAsync_WhenUserSelectedInformalPoliteness_OverridesVoiceDialogSettings()
    {
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedPolitenessLevel(PolitenessLevel.Informal);

        var catalogClient = new FixedFormsCatalogDataClient(CreateCatalog(new VoiceDialogSettings
        {
            PolitenessLevel = PolitenessLevel.Formal
        }));
        var contractClient = new FixedMdaFormContractDataClient(CreateContractWithField());
        var loader = CreateLoader(
            catalogClient,
            contractClient,
            userLanguageState,
            CreateOverrideStore(deviceAllowBargeInOverride: null, applicationAllowBargeInOverride: null));

        var result = await loader.LoadAsync(
            "de",
            "app",
            "form",
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.NotNull(result.Context);
        Assert.Equal(PolitenessLevel.Informal, result.Context!.VoiceSettings.GetPolitenessLevel());
    }

    [Fact]
    public async Task LoadAsync_WhenApplicationOverrideExists_UsesOverride()
    {
        var catalogClient = new FixedFormsCatalogDataClient(CreateCatalog(new VoiceDialogSettings
        {
            AllowBargeIn = false
        }));
        var contractClient = new FixedMdaFormContractDataClient(CreateContractWithField());
        var loader = CreateLoader(
            catalogClient,
            contractClient,
            new UserLanguageState(),
            CreateOverrideStore(deviceAllowBargeInOverride: null, applicationAllowBargeInOverride: true));

        var result = await loader.LoadAsync(
            "de",
            "app",
            "form",
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.NotNull(result.Context);
        Assert.True(result.Context!.VoiceSettings.GetAllowBargeIn());
    }

    [Fact]
    public async Task LoadAsync_WhenDeviceOverrideExists_UsesOverride()
    {
        var catalogClient = new FixedFormsCatalogDataClient(CreateCatalog(new VoiceDialogSettings
        {
            AllowBargeIn = false
        }));
        var contractClient = new FixedMdaFormContractDataClient(CreateContractWithField());
        var loader = CreateLoader(
            catalogClient,
            contractClient,
            new UserLanguageState(),
            CreateOverrideStore(deviceAllowBargeInOverride: true, applicationAllowBargeInOverride: null));

        var result = await loader.LoadAsync(
            "de",
            "app",
            "form",
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.NotNull(result.Context);
        Assert.True(result.Context!.VoiceSettings.GetAllowBargeIn());
    }

    [Fact]
    public async Task LoadAsync_WhenDeviceAndApplicationOverrideExist_DeviceOverrideWins()
    {
        var catalogClient = new FixedFormsCatalogDataClient(CreateCatalog(new VoiceDialogSettings
        {
            AllowBargeIn = false
        }));
        var contractClient = new FixedMdaFormContractDataClient(CreateContractWithField());
        var loader = CreateLoader(
            catalogClient,
            contractClient,
            new UserLanguageState(),
            CreateOverrideStore(deviceAllowBargeInOverride: false, applicationAllowBargeInOverride: true));

        var result = await loader.LoadAsync(
            "de",
            "app",
            "form",
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.NotNull(result.Context);
        Assert.False(result.Context!.VoiceSettings.GetAllowBargeIn());
    }

    [Fact]
    public async Task LoadAsync_WhenContractFormVoiceProfileOverridesAllowBargeIn_UsesContractValue()
    {
        var catalogClient = new FixedFormsCatalogDataClient(CreateCatalog(new VoiceDialogSettings
        {
            AllowBargeIn = false
        }));
        var contractClient = new FixedMdaFormContractDataClient(CreateContractWithField(formVoiceProfile: new FormVoiceProfile
        {
            AllowBargeIn = true
        }));
        var loader = CreateLoader(
            catalogClient,
            contractClient,
            new UserLanguageState(),
            CreateOverrideStore(deviceAllowBargeInOverride: false, applicationAllowBargeInOverride: false));

        var result = await loader.LoadAsync(
            "de",
            "app",
            "form",
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        Assert.NotNull(result.Context);
        Assert.True(result.Context!.VoiceSettings.GetAllowBargeIn());
    }

    [Fact]
    public async Task LoadAsync_WhenContractFormVoiceProfileOverridesRuntimeSettings_UsesContractValues()
    {
        var catalogClient = new FixedFormsCatalogDataClient(CreateCatalog(
            catalogVoiceDialogSettings: new VoiceDialogSettings
            {
                NoInputTimeoutMs = 10000,
                MaxRetries = 3,
                SpeechRate = 1.0,
                AllowBargeIn = false
            },
            applicationVoiceDialogSettings: new VoiceDialogSettings
            {
                NoInputTimeoutMs = 9000,
                MaxRetries = 4,
                SpeechRate = 0.9,
                AllowBargeIn = false
            }));
        var contractClient = new FixedMdaFormContractDataClient(CreateContractWithField(formVoiceProfile: new FormVoiceProfile
        {
            AllowBargeIn = true,
            NoInputTimeoutMs = 8000,
            NoInputMaxRetries = 2,
            SpeechRate = 1.3
        }));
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

        Assert.NotNull(result.Context);
        Assert.Equal(8000, result.Context!.VoiceSettings.GetNoInputTimeoutMs());
        Assert.Equal(2, result.Context.VoiceSettings.GetMaxRetries());
        Assert.Equal(1.3, result.Context.VoiceSettings.GetSpeechRate());
        Assert.True(result.Context.VoiceSettings.GetAllowBargeIn());
    }

    [Fact]
    public async Task LoadAsync_WhenContractFormVoiceProfileConfiguresPauseAfterPrompt_ExposesFormCaptureSettings()
    {
        var catalogClient = new FixedFormsCatalogDataClient(CreateCatalog());
        var contractClient = new FixedMdaFormContractDataClient(CreateContractWithField(formVoiceProfile: new FormVoiceProfile
        {
            PauseAfterPromptMs = 250
        }));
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

        Assert.NotNull(result.Context);
        Assert.Equal(250, result.Context!.CaptureSettings.PauseAfterPromptMs);
        Assert.Same(result.Context.VoiceSettings, result.Context.CaptureSettings.VoiceSettings);
    }

    [Fact]
    public async Task LoadAsync_WhenContractVoiceHintsOmitRuntimeOverrides_UsesMergedCatalogAndApplicationSettings()
    {
        var catalogClient = new FixedFormsCatalogDataClient(CreateCatalog(
            catalogVoiceDialogSettings: new VoiceDialogSettings
            {
                NoInputTimeoutMs = 10000,
                MaxRetries = 3,
                SpeechRate = 1.0,
                AllowBargeIn = false
            },
            applicationVoiceDialogSettings: new VoiceDialogSettings
            {
                NoInputTimeoutMs = 7000,
                MaxRetries = 1,
                SpeechRate = 1.2,
                AllowBargeIn = true
            }));
        var contractClient = new FixedMdaFormContractDataClient(CreateContractWithField());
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

        Assert.NotNull(result.Context);
        Assert.Equal(7000, result.Context!.VoiceSettings.GetNoInputTimeoutMs());
        Assert.Equal(1, result.Context.VoiceSettings.GetMaxRetries());
        Assert.Equal(1.2, result.Context.VoiceSettings.GetSpeechRate());
        Assert.True(result.Context.VoiceSettings.GetAllowBargeIn());
    }
}
