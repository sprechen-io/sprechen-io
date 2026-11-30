using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormVoice;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class VoiceDialogSettingsRuntimeOverridesTests
{
    [Fact]
    public void ApplySelectedPoliteness_WhenNoSelection_ReturnsSameInstance()
    {
        var settings = new VoiceDialogSettings { PolitenessLevel = PolitenessLevel.Formal };
        var userLanguageState = new UserLanguageState();

        var result = VoiceDialogSettingsRuntimeOverrides.ApplySelectedPoliteness(settings, userLanguageState);

        Assert.Same(settings, result);
    }

    [Fact]
    public void ApplySelectedPoliteness_WhenSelectionExists_OverridesPolitenessAndPreservesOtherSettings()
    {
        var settings = CreateConfiguredSettings(allowBargeIn: true);
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedPolitenessLevel(PolitenessLevel.Informal);

        var result = VoiceDialogSettingsRuntimeOverrides.ApplySelectedPoliteness(settings, userLanguageState);

        AssertConfiguredTimingAndConfirmationPreserved(settings, result);
        Assert.True(result.AllowBargeIn.HasValue && result.AllowBargeIn.Value);
        Assert.Equal(PolitenessLevel.Informal, result.PolitenessLevel);
        Assert.Equal(ProgressCalculationBasis.RequiredFieldsOnly, result.ProgressCalculationBasis);
    }

    [Fact]
    public void ApplyAllowBargeInOverride_WhenOverrideMissing_ReturnsSameInstance()
    {
        var settings = new VoiceDialogSettings { AllowBargeIn = false };

        var result = VoiceDialogSettingsRuntimeOverrides.ApplyAllowBargeInOverride(settings, allowBargeIn: null);

        Assert.Same(settings, result);
    }

    [Fact]
    public void ApplyAllowBargeInOverride_WhenOverrideExists_OverridesAndPreservesOtherSettings()
    {
        var settings = CreateConfiguredSettings(allowBargeIn: false);

        var result = VoiceDialogSettingsRuntimeOverrides.ApplyAllowBargeInOverride(settings, allowBargeIn: true);

        AssertConfiguredTimingAndConfirmationPreserved(settings, result);
        Assert.True(result.AllowBargeIn.HasValue && result.AllowBargeIn.Value);
        Assert.Equal(PolitenessLevel.Formal, result.PolitenessLevel);
        Assert.Equal(ProgressCalculationBasis.RequiredFieldsOnly, result.ProgressCalculationBasis);
    }

    [Fact]
    public void ApplyAutoAdvanceAfterCommitOverride_WhenOverrideMissing_ReturnsSameInstance()
    {
        var settings = new VoiceDialogSettings { AutoAdvanceAfterCommit = true };

        var result = VoiceDialogSettingsRuntimeOverrides.ApplyAutoAdvanceAfterCommitOverride(settings, autoAdvanceAfterCommit: null);

        Assert.Same(settings, result);
    }

    [Fact]
    public void ApplyAutoAdvanceAfterCommitOverride_WhenOverrideExists_OverridesAndPreservesOtherSettings()
    {
        var settings = CreateConfiguredSettings(allowBargeIn: true);
        settings.AutoAdvanceAfterCommit = true;

        var result = VoiceDialogSettingsRuntimeOverrides.ApplyAutoAdvanceAfterCommitOverride(settings, autoAdvanceAfterCommit: false);

        AssertConfiguredTimingAndConfirmationPreserved(settings, result);
        Assert.True(result.AllowBargeIn.HasValue && result.AllowBargeIn.Value);
        Assert.False(result.AutoAdvanceAfterCommit.HasValue ? result.AutoAdvanceAfterCommit.Value : true);
        Assert.Equal(PolitenessLevel.Formal, result.PolitenessLevel);
        Assert.Equal(ProgressCalculationBasis.RequiredFieldsOnly, result.ProgressCalculationBasis);
    }

    [Fact]
    public void ApplyNoInputTimeoutOverride_WhenOverrideExists_PreservesSttConfidenceGates()
    {
        var settings = new VoiceDialogSettings
        {
            NoInputTimeoutMs = 10000,
            MaxRetries = 3,
            SttMinConfidenceToAccept = 91,
            SttMinConfidenceToConfirm = 73
        };

        var result = VoiceDialogSettingsRuntimeOverrides.ApplyNoInputTimeoutOverride(settings, noInputTimeoutMs: 18000);

        Assert.NotSame(settings, result);
        Assert.Equal(18000, result.NoInputTimeoutMs);
        Assert.Equal(91, result.SttMinConfidenceToAccept);
        Assert.Equal(73, result.SttMinConfidenceToConfirm);
    }

    [Fact]
    public void ApplyFormVoiceProfile_WhenAllowBargeInOverrideExists_OverridesAndPreservesOtherSettings()
    {
        var settings = CreateConfiguredSettings(allowBargeIn: false);

        var contract = CreateContractWithVoiceProfile(new FormVoiceProfile
        {
            AllowBargeIn = true
        });

        var result = VoiceDialogSettingsRuntimeOverrides.ApplyFormVoiceProfile(settings, contract);

        AssertConfiguredTimingAndConfirmationPreserved(settings, result);
        Assert.True(result.AllowBargeIn.HasValue && result.AllowBargeIn.Value);
        Assert.Equal(PolitenessLevel.Formal, result.PolitenessLevel);
        Assert.Equal(ProgressCalculationBasis.RequiredFieldsOnly, result.ProgressCalculationBasis);
    }

    [Fact]
    public void ApplyFormVoiceProfile_WhenRuntimeOverridesExist_OverridesTimeoutRetryBudgetAndSpeechRate()
    {
        var settings = CreateConfiguredSettings(allowBargeIn: false, noInputTimeoutMs: 10000, speechRate: 1.0);

        var contract = CreateContractWithVoiceProfile(new FormVoiceProfile
        {
            NoInputTimeoutMs = 8000,
            NoInputMaxRetries = 2,
            SpeechRate = 1.3
        });

        var result = VoiceDialogSettingsRuntimeOverrides.ApplyFormVoiceProfile(settings, contract);

        Assert.NotSame(settings, result);
        Assert.Equal(8000, result.NoInputTimeoutMs);
        Assert.Equal(2, result.MaxRetries);
        Assert.Equal(ConfirmationPolicy.Always, result.ConfirmationPolicy);
        Assert.Equal(1.3, result.SpeechRate);
        Assert.Equal(456, result.PauseBetweenItemsMs);
        Assert.Equal(789, result.CancelRefractoryMs);
        Assert.False(result.AllowBargeIn.GetValueOrDefault());
        Assert.Equal(PolitenessLevel.Formal, result.PolitenessLevel);
        Assert.Equal(ProgressCalculationBasis.RequiredFieldsOnly, result.ProgressCalculationBasis);
    }

    private static VoiceDialogSettings CreateConfiguredSettings(
        bool allowBargeIn,
        int noInputTimeoutMs = 1234,
        double speechRate = 1.25)
        => new()
        {
            NoInputTimeoutMs = noInputTimeoutMs,
            MaxRetries = 3,
            ConfirmationPolicy = ConfirmationPolicy.Always,
            SpeechRate = speechRate,
            PauseBetweenItemsMs = 456,
            CancelRefractoryMs = 789,
            AllowBargeIn = allowBargeIn,
            PolitenessLevel = PolitenessLevel.Formal,
            ProgressCalculationBasis = ProgressCalculationBasis.RequiredFieldsOnly
        };

    private static FormContract CreateContractWithVoiceProfile(FormVoiceProfile profile)
        => new()
        {
            Projections = new ContractProjections
            {
                Voice = new VoiceProjection { FormVoiceProfile = profile }
            }
        };

    private static void AssertConfiguredTimingAndConfirmationPreserved(VoiceDialogSettings settings, VoiceDialogSettings result)
    {
        Assert.NotSame(settings, result);
        Assert.Equal(1234, result.NoInputTimeoutMs);
        Assert.Equal(3, result.MaxRetries);
        Assert.Equal(ConfirmationPolicy.Always, result.ConfirmationPolicy);
        Assert.Equal(1.25, result.SpeechRate);
        Assert.Equal(456, result.PauseBetweenItemsMs);
        Assert.Equal(789, result.CancelRefractoryMs);
    }
}
