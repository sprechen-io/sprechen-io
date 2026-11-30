using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;

/// <summary>
/// Löst einen normalisierten gesprochenen Feldnamen auf das erste passende verfügbare Feld auf, damit modellierte Sprachnamen als Sprungziel dienen.
/// </summary>
internal sealed class FormFieldSpokenNameJumpTargetResolver(
    ImmutableArray<string> orderedFieldIds,
    ImmutableDictionary<FieldId, FieldDefinition> fieldsById,
    FormJumpTargetAvailability availability,
    FormJumpTargetTextMatcher textMatcher)
    : FormFieldJumpTargetResolver(orderedFieldIds, fieldsById, availability, textMatcher, static field => field.Projections?.Voice?.Names);
