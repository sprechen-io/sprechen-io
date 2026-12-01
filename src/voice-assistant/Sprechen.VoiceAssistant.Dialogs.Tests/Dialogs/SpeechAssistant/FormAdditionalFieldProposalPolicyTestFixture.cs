using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormAdditionalFieldProposalPolicyTestFixture
{
    internal static FormInterpreterRuntimeOwner CreateInterpreter(FormContract contract)
        => new(contract, "de", ImmutableDictionary<string, string>.Empty);

    internal static FormAdditionalFieldValueCandidate CreateCityCandidate()
        => new(
            FieldId.From("cityField"),
            "Stadt",
            "Berlin",
            "Berlin",
            ValueTypeKinds.String,
            []);

    internal static FormAdditionalFieldValueCandidate CreateNoteCandidate()
        => new(
            FieldId.From("noteField"),
            "Notiz",
            "Park",
            "Park",
            ValueTypeKinds.String,
            []);

    internal static FormContract CreateContract(
        FieldEditability cityEditability = FieldEditability.UserEditable,
        bool constrainCity = false,
        bool cityIsInteger = false,
        bool forbidCityVoiceInput = false,
        bool protectCityReadback = false)
        => AdditionalFieldProposalTestContract.CreateContract(
            includeFlag: false,
            cityEditability: cityEditability,
            constrainCity: constrainCity,
            cityIsInteger: cityIsInteger,
            forbidCityVoiceInput: forbidCityVoiceInput,
            protectCityReadback: protectCityReadback);
}
