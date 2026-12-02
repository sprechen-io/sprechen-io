namespace Sprechen.VoiceAssistant.SelectionDialogRuntime.Dialogs.SpeechAssistant;

/// <summary>
/// Stellt der gemeinsamen Laufzeit die Ansagefunktionen der Formularsitzung bereit. Sprach- und
/// Höflichkeitsvorgaben werden dadurch für reguläre und fehlerbedingte Rückfragen gemeinsam
/// verwendet.
/// </summary>
internal sealed class FormSelectionRuntimePromptProvidersFactory
{
    public SelectionDialogPromptProviders<FormInfo> Create(FormSelectionDialogSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        return new SelectionDialogPromptProviders<FormInfo>(
            phasePrompts: new(
                GetEmptyItemsPromptAsync: (_, _) => Task.FromResult(
                    FormSelectionPromptBuilder.CommonIntentPrompts.GetNoItemsPrompt(
                        session.PromptContext,
                        session.IsoCode,
                        session.PolitenessLevel)),
                GetAnnouncingPromptAsync: (snapshot, _) => Task.FromResult(
                    FormSelectionPromptBuilder.GetAnnouncingPrompt(
                        session.PromptContext,
                        snapshot.VisibleCandidates.Candidates,
                        session.IsoCode,
                        session.PolitenessLevel)),
                GetNoInputPromptAsync: (_, _) => Task.FromResult(
                    FormSelectionPromptBuilder.CommonIntentPrompts.GetNoInputPrompt(
                        session.PromptContext,
                        session.IsoCode,
                        session.PolitenessLevel)),
                GetReListenPromptAsync: (_, _) => Task.FromResult(
                    FormSelectionPromptBuilder.GetReListenPrompt(
                        session.PromptContext,
                        session.IsoCode,
                        session.PolitenessLevel))),
            failurePrompts: new(
                GetCaptureFailedTerminalPromptAsync: (_, _) => Task.FromResult(
                    FormSelectionPromptBuilder.CommonIntentPrompts.GetCaptureFailedTerminalPrompt(
                        session.PromptContext,
                        session.IsoCode,
                        session.PolitenessLevel)),
                GetRecoverableFailurePromptAsync: (_, _) => Task.FromResult(
                    SelectionDialogPrompt.FromText(
                        RecoverableCapturePromptTextResolver.GetRecoverableFailurePrompt(session.IsoCode, session.PolitenessLevel))),
                GetRecognizerUnavailablePromptAsync: (_, _) => Task.FromResult(
                    SelectionDialogPrompt.FromText(
                        RecoverableCapturePromptTextResolver.GetRecognizerUnavailablePrompt(
                            session.IsoCode,
                            session.PolitenessLevel)))),
            getConfirmationPromptAsync: (request, _) => Task.FromResult(
                FormSelectionPromptBuilder.CommonIntentPrompts.ResolveConfirmationPrompt(
                    session.PromptContext,
                    request,
                    session.IsoCode,
                    session.PolitenessLevel)));
    }
}
