using Sprechen.Mda.Contracts.V1;
using Sprechen.Speech.TestDoubles;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormContractTestValues;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSingleFieldContracts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandDialogPrivacyContracts
{
    internal static FormContract CreateSingleForbiddenFieldContract()
    {
        var contract = CreateInputModeContract(InputModes.Voice, InputModes.Keyboard);
        contract.Variables[0].PrivacyClass = PrivacyClass.Secret;
        contract.Variables[0].SensitiveDataPolicy = new SensitiveDataPolicy
        {
            VoiceInputPolicy = SensitiveDataPolicyDefaults.VoiceInputForbidden,
            SilentInputFallback = SensitiveDataPolicyDefaults.SilentInputFallbackKeyboard
        };
        return contract;
    }

    internal static FormContract CreateConsentGatedVoiceFirstContract()
    {
        var contract = CreateReadbackOptInContract();
        contract.Fields[0].PreferredInputModes = [InputModes.Voice, InputModes.Keyboard];
        return contract;
    }

    internal static FormContract CreateConsentGatedContract()
    {
        var contract = CreateReadbackOptInContract();
        contract.Fields[0].PreferredInputModes = [InputModes.Spelling, InputModes.Keyboard];
        return contract;
    }

    internal static FormContract CreateForbiddenThenTextContract()
    {
        var contract = CreateInputModeContract(InputModes.Voice, InputModes.Keyboard);
        contract.Variables.Insert(0, new VariableDefinition
        {
            VariableId = VariableId.From("secret"),
            Name = "secret",
            PrivacyClass = PrivacyClass.Secret,
            SensitiveDataPolicy = new SensitiveDataPolicy
            {
                VoiceInputPolicy = SensitiveDataPolicyDefaults.VoiceInputForbidden,
                SilentInputFallback = SensitiveDataPolicyDefaults.SilentInputFallbackKeyboard
            },
            ValueType = CreateValueType("string")
        });
        contract.Fields.Insert(0, GermanFormTestBuilder.CreateField(
            "secretField", "secret", "Geheimnis", FieldEditability.UserEditable));
        contract.FieldGroups[0].Members.Insert(0, GermanFormTestBuilder.CreateFieldMember("secretField"));
        return contract;
    }

    internal static FormContract CreateReadbackOptInContract()
    {
        var contract = CreateGermanSingleFieldContract(
            "one-field", "one-field", "Ein Feld",
            GermanFormTestBuilder.CreateField("secret", "secret", "Geheim", FieldEditability.UserEditable));
        contract.Variables =
        [
            new VariableDefinition
            {
                VariableId = VariableId.From("secret"),
                Name = "secret",
                ValueType = CreateValueType("string"),
                PrivacyClass = PrivacyClass.Sensitive,
                SensitiveDataPolicy = new SensitiveDataPolicy
                {
                    VoiceInputPolicy = SensitiveDataPolicyDefaults.VoiceInputRecommended,
                    ReadbackPolicy = SensitiveDataPolicyDefaults.ReadbackOptInRequired
                }
            }
        ];
        return contract;
    }
}
