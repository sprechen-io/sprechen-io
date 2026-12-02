namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SelectionDialogRuntimeTestPrompts
{
    internal static SelectionDialogPromptProviders<string> CreatePrompts(
        Action<SelectionDialogTurnSnapshot<string>>? onEmptyItemsPromptSnapshot = null,
        Action<SelectionDialogTurnSnapshot<string>>? onAnnouncingPromptSnapshot = null,
        Action<SelectionConfirmationPromptRequest<string>>? onConfirmationPromptRequest = null,
        string recoverableFailurePromptText = "recoverable-failure",
        string? confirmationPromptText = null)
        => new(
            phasePrompts: new(
                GetEmptyItemsPromptAsync: (snapshot, _) =>
                {
                    onEmptyItemsPromptSnapshot?.Invoke(snapshot);
                    return Task.FromResult(SelectionDialogPrompt.FromText("none"));
                },
                GetAnnouncingPromptAsync: (snapshot, _) =>
                {
                    onAnnouncingPromptSnapshot?.Invoke(snapshot);
                    return Task.FromResult(SelectionDialogPrompt.FromText("announce"));
                },
                GetNoInputPromptAsync: (_, _) => Task.FromResult(SelectionDialogPrompt.FromText("no-input")),
                GetReListenPromptAsync: (_, _) => Task.FromResult(SelectionDialogPrompt.FromText("re-listen"))),
            failurePrompts: new(
                GetCaptureFailedTerminalPromptAsync: (_, _) => Task.FromResult(SelectionDialogPrompt.FromText("capture-failed")),
                GetRecoverableFailurePromptAsync: (_, _) => Task.FromResult(SelectionDialogPrompt.FromText(recoverableFailurePromptText))),
            getConfirmationPromptAsync: (request, _) =>
            {
                onConfirmationPromptRequest?.Invoke(request);
                return Task.FromResult(confirmationPromptText is null
                    ? CreateConfirmationPrompt(request)
                    : SelectionDialogPrompt.FromText(confirmationPromptText));
            });

    private static SelectionDialogPrompt CreateConfirmationPrompt(
        SelectionConfirmationPromptRequest<string> request)
    {
        var candidate = request.Candidate;
        var text = request.Kind switch
        {
            SelectionConfirmationPromptKind.InitialConfirmation =>
                $"confirmation-initial:{candidate.DisplayName}",
            SelectionConfirmationPromptKind.LowConfidenceConfirmation =>
                $"confirmation-low:{candidate.DisplayName}",
            SelectionConfirmationPromptKind.ExplicitAuthorization =>
                $"confirmation-explicit:{candidate.StableNumber}:{candidate.DisplayName}",
            SelectionConfirmationPromptKind.VerificationUnavailable =>
                $"confirmation-verification-unavailable:{candidate.DisplayName}",
            SelectionConfirmationPromptKind.NotOpenedReselect =>
                $"confirmation-not-opened:{candidate.DisplayName}",
            SelectionConfirmationPromptKind.Cancellation =>
                $"confirmation-cancel:{candidate.DisplayName}",
            SelectionConfirmationPromptKind.ContextualHelp =>
                $"confirmation-help:{request.Stage}:{candidate.StableNumber}:{candidate.DisplayName}",
            SelectionConfirmationPromptKind.NoInputReminder =>
                $"confirmation-repeat:{candidate.DisplayName}",
            SelectionConfirmationPromptKind.ActiveStage =>
                request.ActiveStagePrompt?.Text
                ?? throw new InvalidOperationException("An active-stage test prompt is required."),
            SelectionConfirmationPromptKind.ActiveStageList =>
                $"confirmation-list:{string.Join(
                    "|",
                    request.RetainedCandidates.Select(
                        retained => $"{retained.StableNumber}:{retained.DisplayName}"))} " +
                (request.ActiveStagePrompt?.Text
                 ?? throw new InvalidOperationException("An active-stage list test prompt is required.")),
            SelectionConfirmationPromptKind.VerificationFailedTerminal =>
                $"confirmation-verification-failed:{candidate.DisplayName}",
            SelectionConfirmationPromptKind.RepairExhaustedTerminal =>
                $"confirmation-repair-exhausted:{candidate.DisplayName}",
            _ => throw new ArgumentOutOfRangeException(nameof(request), request.Kind, "Unknown test prompt kind.")
        };
        return SelectionDialogPrompt.FromText(text);
    }
}
