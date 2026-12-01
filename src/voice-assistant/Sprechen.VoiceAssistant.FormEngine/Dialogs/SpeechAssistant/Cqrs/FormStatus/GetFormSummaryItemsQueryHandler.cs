using System.Collections.Immutable;
using Sprechen.Common.Cqrs;
using Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormStatus;

/// <summary>
/// Projiziert die aktuellen Formularwerte in Formularreihenfolge und prüft
/// für jeden Wert die Vorlesefreigabe ohne ausdrückliche Einwilligung.
/// </summary>
internal sealed class GetFormSummaryItemsQueryHandler : IQueryHandler<GetFormSummaryItemsQuery, ImmutableArray<FormSummaryItem>>
{
    private readonly FormMutableStateStore _mutableState;
    private readonly FormSummaryProjectionBuilder _summaryProjectionBuilder;
    private readonly FormPrivacyReadbackPolicy _privacyReadbackPolicy;

    public GetFormSummaryItemsQueryHandler(
        FormMutableStateStore mutableState,
        FormSummaryProjectionBuilder summaryProjectionBuilder,
        FormPrivacyReadbackPolicy privacyReadbackPolicy)
    {
        _mutableState = mutableState ?? throw new ArgumentNullException(nameof(mutableState));
        _summaryProjectionBuilder = summaryProjectionBuilder ?? throw new ArgumentNullException(nameof(summaryProjectionBuilder));
        _privacyReadbackPolicy = privacyReadbackPolicy ?? throw new ArgumentNullException(nameof(privacyReadbackPolicy));
    }

    public Task<ImmutableArray<FormSummaryItem>> HandleAsync(GetFormSummaryItemsQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        return Task.FromResult(_summaryProjectionBuilder.BuildSummaryItems(
            _mutableState.ValuesByVariableId,
            variableId => _privacyReadbackPolicy.CanSpeakValueInConfirmation(variableId, explicitOptIn: false)));
    }
}
