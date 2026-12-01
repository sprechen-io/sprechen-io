using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;

/// <summary>
/// Ordnet eine normalisierte Feldbezeichnung dem ersten passenden verfügbaren Feld zu.
/// </summary>
internal sealed class FormFieldLabelJumpTargetResolver(
    ImmutableArray<string> orderedFieldIds,
    ImmutableDictionary<FieldId, FieldDefinition> fieldsById,
    FormJumpTargetAvailability availability,
    FormJumpTargetTextMatcher textMatcher)
    : FormFieldJumpTargetResolver(orderedFieldIds, fieldsById, availability, textMatcher, static field => field.Label);
