using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormVoice;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

[Collection(FormContractPreflightGraphAndValueCollection.Name)]
public sealed class FormContractPreflightVoiceProfileTests
{
    [Fact]
    public void Validate_WhenNoInputTimeoutMsNegative_EmitsSettingsInvalid()
    {
        var contract = CreateContractWithVoiceProfile(new FormVoiceProfile
        {
            NoInputTimeoutMs = -1
        });

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, e => e.Code == PreflightCodes.ErrorSettingsInvalid);
    }

    [Fact]
    public void Validate_WhenSttConfidenceToAcceptExceeds100_EmitsSettingsInvalid()
    {
        var contract = CreateContractWithVoiceProfile(new FormVoiceProfile
        {
            SttMinConfidenceToAccept = 101
        });

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, e => e.Code == PreflightCodes.ErrorSettingsInvalid);
    }

    [Fact]
    public void Validate_WhenSttConfidenceInverted_EmitsSettingsInvalid()
    {
        var contract = CreateContractWithVoiceProfile(new FormVoiceProfile
        {
            SttMinConfidenceToAccept = 50,
            SttMinConfidenceToConfirm = 90
        });

        var result = FormContractPreflight.Validate(contract);

        Assert.Contains(result.Errors, e =>
            e.Code == PreflightCodes.ErrorSettingsInvalid
            && e.Path == "$.projections.voice.formVoiceProfile.sttMinConfidenceToConfirm");
    }

    [Fact]
    public void Validate_WhenVoiceHintsAllValid_NoSettingsError()
    {
        var contract = CreateContractWithVoiceProfile(new FormVoiceProfile
        {
            NoInputTimeoutMs = 5000,
            NoInputMaxRetries = 3,
            SttMinConfidenceToAccept = 85,
            SttMinConfidenceToConfirm = 60,
            PauseAfterPromptMs = 200,
            SpeechRate = 1.0
        });

        var result = FormContractPreflight.Validate(contract);

        Assert.DoesNotContain(result.Errors, e => e.Code == PreflightCodes.ErrorSettingsInvalid);
    }

    private static FormContract CreateContractWithVoiceProfile(FormVoiceProfile formVoiceProfile)
    {
        var contract = CreateNameContract();
        contract.Projections = new ContractProjections
        {
            Voice = new VoiceProjection { FormVoiceProfile = formVoiceProfile }
        };
        return contract;
    }
}
