using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormNavigation;

/// <summary>
/// Verbindet die Suche nach dem nächsten oder vorherigen verfügbaren Feld mit dem
/// anschließenden Fokuswechsel für die Formularnavigation.
/// </summary>
internal static class FocusNavigationTransitions
{
    public static (FieldId? PreviousFieldId, FieldId? TargetFieldId) TryMoveNext(
        FieldId? currentFieldId,
        IReadOnlyList<string> orderedFieldIds,
        Func<FieldId, bool> isFieldInputAvailable,
        FieldNavigation.TryGetFieldIndex tryGetFieldIndex,
        Action<FieldId> setCurrentFocus)
    {
        return TryMove(
            currentFieldId,
            orderedFieldIds,
            isFieldInputAvailable,
            tryGetFieldIndex,
            setCurrentFocus,
            FieldNavigation.TryFindNextAvailableField);
    }

    public static (FieldId? PreviousFieldId, FieldId? TargetFieldId) TryMoveBack(
        FieldId? currentFieldId,
        IReadOnlyList<string> orderedFieldIds,
        Func<FieldId, bool> isFieldInputAvailable,
        FieldNavigation.TryGetFieldIndex tryGetFieldIndex,
        Action<FieldId> setCurrentFocus)
    {
        return TryMove(
            currentFieldId,
            orderedFieldIds,
            isFieldInputAvailable,
            tryGetFieldIndex,
            setCurrentFocus,
            FieldNavigation.TryFindPreviousAvailableField);
    }

    private static (FieldId? PreviousFieldId, FieldId? TargetFieldId) TryMove(
        FieldId? currentFieldId,
        IReadOnlyList<string> orderedFieldIds,
        Func<FieldId, bool> isFieldInputAvailable,
        FieldNavigation.TryGetFieldIndex tryGetFieldIndex,
        Action<FieldId> setCurrentFocus,
        TryFindAdjacentField tryFindAdjacentField)
    {
        ArgumentNullException.ThrowIfNull(orderedFieldIds);
        ArgumentNullException.ThrowIfNull(isFieldInputAvailable);
        ArgumentNullException.ThrowIfNull(tryGetFieldIndex);
        ArgumentNullException.ThrowIfNull(setCurrentFocus);
        ArgumentNullException.ThrowIfNull(tryFindAdjacentField);

        if (!tryFindAdjacentField(
                currentFieldId,
                orderedFieldIds,
                isFieldInputAvailable,
                tryGetFieldIndex,
                out var adjacentFieldId)
            || currentFieldId is null
            || adjacentFieldId is not { } adjacent)
        {
            return (currentFieldId, null);
        }

        setCurrentFocus(adjacent);
        return (currentFieldId, adjacent);
    }

    private delegate bool TryFindAdjacentField(
        FieldId? currentFieldId,
        IReadOnlyList<string> orderedFieldIds,
        Func<FieldId, bool> isFieldInputAvailable,
        FieldNavigation.TryGetFieldIndex tryGetFieldIndex,
        out FieldId? targetFieldId);
}
