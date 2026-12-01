using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;

internal sealed class MultiSlotFieldValueParser(
    IFormValueParser valueParser,
    FormFieldInputModeAvailabilityPolicy inputModeAvailabilityPolicy)
{
    private readonly IFormValueParser _valueParser = valueParser ?? throw new ArgumentNullException(nameof(valueParser));
    private readonly FormFieldInputModeAvailabilityPolicy _inputModeAvailabilityPolicy = inputModeAvailabilityPolicy
        ?? throw new ArgumentNullException(nameof(inputModeAvailabilityPolicy));

    internal bool TryParseInput(
        FieldDefinition field,
        string valueTypeKind,
        string valueSegment,
        ImmutableArray<FormChoiceOption> options,
        out string canonicalValue)
    {
        var preferredInputModes = _inputModeAvailabilityPolicy.ResolvePreferredInputModes(field, field.FieldId);
        return _valueParser.TryParseInput(
            field.CodeStyle,
            valueTypeKind,
            valueSegment,
            options,
            preferredInputModes,
            out canonicalValue);
    }
}
