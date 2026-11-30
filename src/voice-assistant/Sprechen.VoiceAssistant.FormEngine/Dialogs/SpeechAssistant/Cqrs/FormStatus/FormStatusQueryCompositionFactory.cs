namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormStatus;

/// <summary>
/// Verbindet die Statusabfragen mit den Diensten und dem Zustand desselben Formularlaufs.
/// </summary>
internal static class FormStatusQueryCompositionFactory
{
    public static ICqrsFormStatusExecutor Create(FormMutableStateStore mutableState, FormDialogDependencies services)
    {
        var validateAllHandler = new ValidateAllQueryHandler(services.ValidationService, services.VisibilityService);

        return new CqrsFormStatusExecutor(
            new GetValuesSnapshotQueryHandler(mutableState, services.VisibilityService),
            new GetDiscoverySnapshotQueryHandler(
                services.DiscoveryProjectionService,
                services.FocusedFieldSnapshotBuilder,
                services.VisibilityService),
            new GetFormStatusSnapshotQueryHandler(
                mutableState,
                services.StatusProjectionService,
                services.FocusedFieldSnapshotBuilder,
                services.VisibilityService,
                validateAllHandler),
            new GetDetailedFormStatusQueryHandler(
                services.StatusProjectionService,
                services.ValidationService,
                services.VisibilityService,
                mutableState),
            new GetFormSummaryItemsQueryHandler(
                mutableState,
                services.SummaryProjectionService,
                services.PrivacyReadbackPolicy),
            validateAllHandler);
    }
}
