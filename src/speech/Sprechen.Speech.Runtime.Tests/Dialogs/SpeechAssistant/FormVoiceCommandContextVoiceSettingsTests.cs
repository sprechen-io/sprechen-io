using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormVoice;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandContextLoaderTestData;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandContextVoiceSettingsTests
{
    [Fact]
    public async Task LoadAsync_WhenUserSelectedInformalPoliteness_OverridesVoiceDialogSettings()
    {
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedPolitenessLevel(PolitenessLevel.Informal);

        var catalog = CreateCatalog(new VoiceDialogSettings
        {
            PolitenessLevel = PolitenessLevel.Formal
        });

        var result = await LoadGermanFormAsync(catalog, userLanguageState: userLanguageState);

        Assert.NotNull(result.Context);
        Assert.Equal(PolitenessLevel.Informal, result.Context!.VoiceSettings.GetPolitenessLevel());
    }

    [Fact]
    public async Task LoadAsync_WhenApplicationOverrideExists_UsesOverride()
    {
        var catalog = CreateCatalog(new VoiceDialogSettings
        {
            AllowBargeIn = false
        });

        var result = await LoadGermanFormAsync(catalog, applicationAllowBargeInOverride: true);

        Assert.NotNull(result.Context);
        Assert.True(result.Context!.VoiceSettings.GetAllowBargeIn());
    }

    [Fact]
    public async Task LoadAsync_WhenDeviceOverrideExists_UsesOverride()
    {
        var catalog = CreateCatalog(new VoiceDialogSettings
        {
            AllowBargeIn = false
        });

        var result = await LoadGermanFormAsync(catalog, deviceAllowBargeInOverride: true);

        Assert.NotNull(result.Context);
        Assert.True(result.Context!.VoiceSettings.GetAllowBargeIn());
    }

    [Fact]
    public async Task LoadAsync_WhenDeviceAndApplicationOverrideExist_DeviceOverrideWins()
    {
        var catalog = CreateCatalog(new VoiceDialogSettings
        {
            AllowBargeIn = false
        });

        var result = await LoadGermanFormAsync(
            catalog,
            deviceAllowBargeInOverride: false,
            applicationAllowBargeInOverride: true);

        Assert.NotNull(result.Context);
        Assert.False(result.Context!.VoiceSettings.GetAllowBargeIn());
    }

    [Fact]
    public async Task LoadAsync_WhenContractFormVoiceProfileOverridesAllowBargeIn_UsesContractValue()
    {
        var catalog = CreateCatalog(new VoiceDialogSettings
        {
            AllowBargeIn = false
        });
        var contract = CreateContractWithField(formVoiceProfile: new FormVoiceProfile
        {
            AllowBargeIn = true
        });

        var result = await LoadGermanFormAsync(
            catalog,
            contract,
            deviceAllowBargeInOverride: false,
            applicationAllowBargeInOverride: false);

        Assert.NotNull(result.Context);
        Assert.True(result.Context!.VoiceSettings.GetAllowBargeIn());
    }

    [Fact]
    public async Task LoadAsync_WhenContractFormVoiceProfileOverridesRuntimeSettings_UsesContractValues()
    {
        var catalog = CreateCatalog(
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
            });
        var contract = CreateContractWithField(formVoiceProfile: new FormVoiceProfile
        {
            AllowBargeIn = true,
            NoInputTimeoutMs = 8000,
            NoInputMaxRetries = 2,
            SpeechRate = 1.3
        });

        var result = await LoadGermanFormAsync(catalog, contract);

        Assert.NotNull(result.Context);
        Assert.Equal(8000, result.Context!.VoiceSettings.GetNoInputTimeoutMs());
        Assert.Equal(2, result.Context.VoiceSettings.GetMaxRetries());
        Assert.Equal(1.3, result.Context.VoiceSettings.GetSpeechRate());
        Assert.True(result.Context.VoiceSettings.GetAllowBargeIn());
    }

    [Fact]
    public async Task LoadAsync_WhenContractFormVoiceProfileConfiguresPauseAfterPrompt_ExposesFormCaptureSettings()
    {
        var catalog = CreateCatalog();
        var contract = CreateContractWithField(formVoiceProfile: new FormVoiceProfile
        {
            PauseAfterPromptMs = 250
        });

        var result = await LoadGermanFormAsync(catalog, contract);

        Assert.NotNull(result.Context);
        Assert.Equal(250, result.Context!.CaptureSettings.PauseAfterPromptMs);
        Assert.Same(result.Context.VoiceSettings, result.Context.CaptureSettings.VoiceSettings);
    }

    [Fact]
    public async Task LoadAsync_WhenContractVoiceHintsOmitRuntimeOverrides_UsesMergedCatalogAndApplicationSettings()
    {
        var catalog = CreateCatalog(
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
            });

        var result = await LoadGermanFormAsync(catalog);

        Assert.NotNull(result.Context);
        Assert.Equal(7000, result.Context!.VoiceSettings.GetNoInputTimeoutMs());
        Assert.Equal(1, result.Context.VoiceSettings.GetMaxRetries());
        Assert.Equal(1.2, result.Context.VoiceSettings.GetSpeechRate());
        Assert.True(result.Context.VoiceSettings.GetAllowBargeIn());
    }
}
