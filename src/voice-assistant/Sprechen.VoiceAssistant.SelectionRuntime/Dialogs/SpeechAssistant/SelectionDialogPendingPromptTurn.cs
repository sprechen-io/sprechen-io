using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.SelectionRuntime.Dialogs.SpeechAssistant;

/// <summary>
/// Führt ausstehende Auswahlansagen aus und hält vorgezogene Aufnahmeergebnisse für die folgende
/// Phase bereit. Bestätigungsphase und Zuhörphase bestimmen dabei Aufnahmemodus und
/// Schlüsselbegriffe.
/// </summary>
internal sealed class SelectionDialogPendingPromptTurn<TSelection, TResult>
    where TSelection : class
{
    private readonly SelectionDialogExecutionDefinition<TSelection, TResult> _definition;

    public SelectionDialogPendingPromptTurn(SelectionDialogExecutionDefinition<TSelection, TResult> definition)
    {
        _definition = definition ?? throw new ArgumentNullException(nameof(definition));
    }

    public async Task RunAsync(
        SelectionDialogRunState<TSelection> state,
        CancellationToken cancellationToken)
    {
        var pendingPrompt = state.PendingPrompt;
        if (pendingPrompt is null)
        {
            return;
        }

        state.LastPrompt = pendingPrompt;
        if (state.Phase is SelectionDialogPhase.Listening or SelectionDialogPhase.Confirming)
        {
            // Die folgende Phase verwendet die hier aufgenommene Antwort. Deshalb wird
            // der Aufnahmemodus bereits bei der Ansage gewählt: kurze Antworten für
            // Bestätigungen, gewöhnlicher Aufnahmemodus für die Auswahl.
            state.PrefetchedCaptureResult = await _definition.Settings.Speech
                .SpeakAndListenAsync(
                    pendingPrompt,
                    _definition.Settings.IsoCode,
                    _definition.Settings.InteractionSettings,
                    _definition.Settings.NoInputTimeoutMs,
                    cancellationToken,
                    // Erkennungshinweise wie den Aufnahmemodus anhand der aktuellen Phase wählen,
                    // damit sie zur vorgezogenen Aufnahme und Bestätigungsstufe passen.
                    ResolveKeyterms(_definition.Settings, state, ResolveCaptureMode(state)),
                    ResolveCaptureMode(state))
                .ConfigureAwait(false);
        }
        else
        {
            await SpeakPromptAsync(pendingPrompt, cancellationToken).ConfigureAwait(false);
        }

        state.PendingPrompt = null;
    }

    internal static Task<SpeechCaptureResult> CaptureAsync(
        SelectionDialogExecutionSettings<TSelection> settings,
        SelectionDialogRunState<TSelection> state,
        SpeechCaptureMode captureMode,
        CancellationToken cancellationToken)
    {
        if (state.PrefetchedCaptureResult is { } prefetched)
        {
            return Task.FromResult(prefetched);
        }

        return settings.Speech.ListenAsync(
            settings.IsoCode,
            settings.NoInputTimeoutMs,
            cancellationToken,
            ResolveKeyterms(settings, state, captureMode),
            captureMode);
    }

    internal static async Task<SelectionDialogPrompt?> ResolveConfirmationPromptAsync(
        SelectionDialogPromptProviders<TSelection> promptProviders,
        SelectionConfirmationTransitionDecision<TSelection> decision,
        SelectionDialogRunState<TSelection> state,
        SelectionDialogPhase phase,
        CancellationToken cancellationToken)
    {
        if (decision.PromptKind is not { } promptKind)
        {
            return null;
        }

        var confirming = phase == SelectionDialogPhase.Confirming;
        var candidate = decision.ExpectedCandidate
            ?? throw new SelectionCandidateStateException(confirming
                ? "A confirmation transition prompt requires the retained candidate."
                : "A policy-owned selection prompt requires the retained candidate.");
        var stage = decision.NextStage ?? (confirming ? state.ConfirmationCaptureStage : null)
            ?? throw new SelectionCandidateStateException(confirming
                ? "A confirmation transition prompt requires one active or next capture stage."
                : "A policy-owned selection prompt requires a confirmation stage.");
        return await promptProviders
            .GetConfirmationPromptAsync(
                new SelectionConfirmationPromptRequest<TSelection>(
                    promptKind,
                    candidate,
                    state.InitialCandidates,
                    stage,
                    state.ActiveConfirmationPrompt),
                cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task ApplySpokenPromptAsync(
        SelectionDialogRunState<TSelection> state,
        SelectionDialogPrompt? spokenPrompt,
        CancellationToken cancellationToken)
    {
        if (spokenPrompt is null || !spokenPrompt.HasContent)
        {
            return;
        }

        if (state.Phase is SelectionDialogPhase.Listening or SelectionDialogPhase.Confirming)
        {
            state.PendingPrompt = spokenPrompt;
            return;
        }

        state.LastPrompt = spokenPrompt;
        await SpeakPromptAsync(spokenPrompt, cancellationToken).ConfigureAwait(false);
    }

    public Task SpeakPromptAsync(
        SelectionDialogPrompt prompt,
        CancellationToken cancellationToken)
    {
        return _definition.Settings.Speech.SpeakAsync(
            prompt,
            _definition.Settings.IsoCode,
            _definition.Settings.InteractionSettings,
            cancellationToken);
    }

    private static SpeechKeyterms? ResolveKeyterms(
        SelectionDialogExecutionSettings<TSelection> settings,
        SelectionDialogRunState<TSelection> state,
        SpeechCaptureMode captureMode)
        => captureMode == SpeechCaptureMode.ShortConfirmation
            ? settings.Keyterms?.ForConfirming(
                state.ConfirmationCaptureStage ?? SelectionConfirmationCaptureStage.Initial)
            : settings.Keyterms?.ForListening();

    private static SpeechCaptureMode ResolveCaptureMode(SelectionDialogRunState<TSelection> state)
        => state.Phase == SelectionDialogPhase.Confirming
            ? SpeechCaptureMode.ShortConfirmation
            : SpeechCaptureMode.Listening;
}
