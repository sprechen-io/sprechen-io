using Sprechen.Common.Cqrs;
using Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormStatus;

/// <summary>
/// Erstellt den Formularstatus aus dem aktuellen Fokus, den gespeicherten Werten
/// und der Validierung der effektiv sichtbaren Felder.
/// </summary>
internal sealed class GetFormStatusSnapshotQueryHandler : IQueryHandler<GetFormStatusSnapshotQuery, FormStatusSnapshot>
{
    private readonly FormMutableStateStore _mutableState;
    private readonly FormStatusProjectionBuilder _statusProjectionBuilder;
    private readonly FormFocusedFieldSnapshotBuilder _focusedFieldSnapshotBuilder;
    private readonly FormFieldVisibilityPolicy _visibilityPolicy;
    private readonly ValidateAllQueryHandler _validateAllHandler;

    public GetFormStatusSnapshotQueryHandler(
        FormMutableStateStore mutableState,
        FormStatusProjectionBuilder statusProjectionBuilder,
        FormFocusedFieldSnapshotBuilder focusedFieldSnapshotBuilder,
        FormFieldVisibilityPolicy visibilityPolicy,
        ValidateAllQueryHandler validateAllHandler)
    {
        _mutableState = mutableState ?? throw new ArgumentNullException(nameof(mutableState));
        _statusProjectionBuilder = statusProjectionBuilder ?? throw new ArgumentNullException(nameof(statusProjectionBuilder));
        _focusedFieldSnapshotBuilder = focusedFieldSnapshotBuilder ?? throw new ArgumentNullException(nameof(focusedFieldSnapshotBuilder));
        _visibilityPolicy = visibilityPolicy ?? throw new ArgumentNullException(nameof(visibilityPolicy));
        _validateAllHandler = validateAllHandler ?? throw new ArgumentNullException(nameof(validateAllHandler));
    }

    public async Task<FormStatusSnapshot> HandleAsync(GetFormStatusSnapshotQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var field = _focusedFieldSnapshotBuilder.Build();
        var violations = await _validateAllHandler.HandleAsync(new ValidateAllQuery(), cancellationToken).ConfigureAwait(false);
        return _statusProjectionBuilder.BuildStatusSnapshot(
            field,
            _mutableState.ValuesByVariableId,
            violations,
            _visibilityPolicy.IsFieldEffectivelyVisible);
    }
}
