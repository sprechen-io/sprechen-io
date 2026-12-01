using System.Collections.Immutable;
using Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormStatus;

/// <summary>
/// Leitet lesende Anfragen des Formularlaufs an die zuständigen CQRS-Handler weiter.
/// </summary>
internal sealed class CqrsFormStatusExecutor : ICqrsFormStatusExecutor
{
    private readonly GetValuesSnapshotQueryHandler _getValuesSnapshotHandler;
    private readonly GetDiscoverySnapshotQueryHandler _getDiscoverySnapshotHandler;
    private readonly GetFormStatusSnapshotQueryHandler _getFormStatusSnapshotHandler;
    private readonly GetDetailedFormStatusQueryHandler _getDetailedFormStatusHandler;
    private readonly GetFormSummaryItemsQueryHandler _getFormSummaryItemsHandler;
    private readonly ValidateAllQueryHandler _validateAllHandler;

    public CqrsFormStatusExecutor(
        GetValuesSnapshotQueryHandler getValuesSnapshotHandler,
        GetDiscoverySnapshotQueryHandler getDiscoverySnapshotHandler,
        GetFormStatusSnapshotQueryHandler getFormStatusSnapshotHandler,
        GetDetailedFormStatusQueryHandler getDetailedFormStatusHandler,
        GetFormSummaryItemsQueryHandler getFormSummaryItemsHandler,
        ValidateAllQueryHandler validateAllHandler)
    {
        _getValuesSnapshotHandler = getValuesSnapshotHandler ?? throw new ArgumentNullException(nameof(getValuesSnapshotHandler));
        _getDiscoverySnapshotHandler = getDiscoverySnapshotHandler ?? throw new ArgumentNullException(nameof(getDiscoverySnapshotHandler));
        _getFormStatusSnapshotHandler = getFormStatusSnapshotHandler ?? throw new ArgumentNullException(nameof(getFormStatusSnapshotHandler));
        _getDetailedFormStatusHandler = getDetailedFormStatusHandler ?? throw new ArgumentNullException(nameof(getDetailedFormStatusHandler));
        _getFormSummaryItemsHandler = getFormSummaryItemsHandler ?? throw new ArgumentNullException(nameof(getFormSummaryItemsHandler));
        _validateAllHandler = validateAllHandler ?? throw new ArgumentNullException(nameof(validateAllHandler));
    }

    public Task<ImmutableDictionary<string, string>> GetValuesSnapshotAsync()
        => _getValuesSnapshotHandler.HandleAsync(new GetValuesSnapshotQuery());

    public Task<FormDiscoverySnapshot> GetDiscoverySnapshotAsync()
        => _getDiscoverySnapshotHandler.HandleAsync(new GetDiscoverySnapshotQuery());

    public Task<FormStatusSnapshot> GetStatusSnapshotAsync()
        => _getFormStatusSnapshotHandler.HandleAsync(new GetFormStatusSnapshotQuery());

    public Task<FormDetailedStatusSnapshot> GetDetailedStatusSnapshotAsync()
        => _getDetailedFormStatusHandler.HandleAsync(new GetDetailedFormStatusQuery());

    public Task<ImmutableArray<FormSummaryItem>> BuildSummaryItemsAsync()
        => _getFormSummaryItemsHandler.HandleAsync(new GetFormSummaryItemsQuery());

    public Task<ImmutableArray<FormConstraintViolation>> ValidateAllAsync()
        => _validateAllHandler.HandleAsync(new ValidateAllQuery());
}
