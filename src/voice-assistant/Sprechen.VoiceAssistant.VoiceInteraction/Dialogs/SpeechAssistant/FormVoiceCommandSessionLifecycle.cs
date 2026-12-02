namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

/// <summary>
/// Eröffnet Formularsitzungen, bindet ihre Laufzeit an die Evaluation und
/// koordiniert die Annahme und lokale Festschreibung des Abschlusses.
/// </summary>
internal sealed class FormVoiceCommandSessionLifecycle(
    IEvaluationSessionTelemetry evaluationTelemetry,
    IEvaluationFormTelemetry evaluationFormTelemetry,
    ISpeechCaptureFeedback speechCaptureFeedback,
    IFormDialogRuntimeFactory runtimeFactory,
    FormVoiceCommandSessionSurfacePublisher surfacePublisher,
    FormVoiceCommandTerminalFeedbackOwner terminalFeedbackOwner)
{
    private readonly IEvaluationSessionTelemetry _evaluationTelemetry = evaluationTelemetry ?? throw new ArgumentNullException(nameof(evaluationTelemetry));
    private readonly IEvaluationFormTelemetry _evaluationFormTelemetry = evaluationFormTelemetry ?? throw new ArgumentNullException(nameof(evaluationFormTelemetry));
    private readonly ISpeechCaptureFeedback _speechCaptureFeedback = speechCaptureFeedback ?? throw new ArgumentNullException(nameof(speechCaptureFeedback));
    private readonly IFormDialogRuntimeFactory _runtimeFactory = runtimeFactory ?? throw new ArgumentNullException(nameof(runtimeFactory));
    private readonly FormVoiceCommandSessionSurfacePublisher _surfacePublisher = surfacePublisher ?? throw new ArgumentNullException(nameof(surfacePublisher));
    private readonly FormVoiceCommandTerminalFeedbackOwner _terminalFeedbackOwner = terminalFeedbackOwner ?? throw new ArgumentNullException(nameof(terminalFeedbackOwner));
    private readonly FormVoiceCommandTaskCompletionResolver _taskCompletionResolver = new();

    internal async Task<(EvaluationSession? Session, VoiceCommandDialogResult? EarlyResult)> StartAsync(
        FormVoiceCommandContext context, CancellationToken cancellationToken)
    {
        EvaluationSession session;
        try
        {
            session = await _evaluationTelemetry.StartSessionAsync(
                    context.ApplicationId,
                    context.Contract.FormId.Value,
                    context.IsoCode,
                    EvaluationChannel.Voice,
                    cancellationToken)
                .ConfigureAwait(false);
        }
        catch (EvaluationSessionAlreadyActiveException)
        {
            await _terminalFeedbackOwner.ReportOtherTabAsync(
                    context.IsoCode,
                    _terminalFeedbackOwner.RequiredWorkToken)
                .ConfigureAwait(false);
            throw;
        }
        catch (EvaluationTelemetryDeliveryRejectedException)
        {
            _surfacePublisher.Stop();
            await _terminalFeedbackOwner
                .ReportPermanentFailureAsync(context.IsoCode, _terminalFeedbackOwner.RequiredWorkToken)
                .ConfigureAwait(false);
            return (null, VoiceCommandLifecycleResults.Abandoned(
                context.Contract.ApplicationId,
                context.Contract.FormId,
                context.ValuesByVariableId));
        }

        if (session.RestoredTerminal is not { } restoredTerminal)
        {
            return (session, null);
        }

        var restoredAcceptance = await _terminalFeedbackOwner
            .AwaitRestoredAcceptanceAsync(restoredTerminal.Acceptance, context.IsoCode)
            .ConfigureAwait(false);
        await _terminalFeedbackOwner
            .AwaitLocalCommitAsync(_evaluationTelemetry, restoredAcceptance, context.IsoCode)
            .ConfigureAwait(false);
        _surfacePublisher.Stop();
        return (null, await _terminalFeedbackOwner
            .PublishRestoredAsync(context, restoredTerminal.TerminationClassification)
            .ConfigureAwait(false));
    }

    internal IFormDialogRuntime CreateRuntime(FormVoiceCommandContext context, EvaluationSession session)
    {
        var loopGuardFeedback = new FormRuleLoopGuardFeedback(_evaluationFormTelemetry, _speechCaptureFeedback, session);
        return _runtimeFactory.Create(context, session.SessionId, loopGuardFeedback);
    }

    internal FormVoiceCommandStateTracker CreateStateTracker(EvaluationSession session)
        => new(_evaluationTelemetry, session);

    internal async Task<(ParticipantTaskTerminationClassification TerminationClassification, EvaluationSessionAcceptance? Acceptance)>
        EndAndAwaitAcceptanceAsync(
            EvaluationSession session,
            IFormDialogRuntime? runtime,
            FormVoiceCommandSessionRunResult runResult,
            bool technicalFailure,
            string isoCode)
    {
        // Den verfügbaren Formularzustand vor dem Sitzungsende erfassen.
        var taskCompletion = await _taskCompletionResolver.ResolveAsync(runtime, runResult, technicalFailure)
            .ConfigureAwait(false);
        var acceptanceTask = _evaluationTelemetry.EndSessionAsync(
            session,
            runResult.Outcome,
            taskCompletion,
            _terminalFeedbackOwner.RequiredWorkToken);
        var acceptance = await _terminalFeedbackOwner
            .AwaitAcceptanceAsync(acceptanceTask, isoCode)
            .ConfigureAwait(false);
        return (taskCompletion.TerminationClassification, acceptance);
    }

    internal async Task CommitAndAnnounceAsync(
        FormVoiceCommandContext context,
        ParticipantTaskTerminationClassification terminationClassification,
        EvaluationSessionAcceptance? acceptance)
    {
        if (acceptance is not null)
        {
            await _terminalFeedbackOwner
                .AwaitLocalCommitAsync(_evaluationTelemetry, acceptance, context.IsoCode)
                .ConfigureAwait(false);
        }

        await _terminalFeedbackOwner.AnnounceAsync(context, terminationClassification).ConfigureAwait(false);
    }
}
