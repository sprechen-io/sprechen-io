using System.Collections.Immutable;
using Microsoft.Extensions.Logging;
using Sprechen.Contracts.FormSurfaces;

namespace Sprechen.VoiceAssistant.VoiceInteraction.Dialogs.SpeechAssistant;

/// <summary>
/// Führt den Formulardialog aus und steuert die Ausgabe nach dem Sitzungsabschluss.
/// </summary>
internal sealed class FormVoiceCommandSessionRunner : IFormVoiceCommandSessionRunner
{
    private readonly FormVoiceCommandSessionLifecycle _sessionLifecycle;
    private readonly FormVoiceCommandSessionSurfacePublisher _surfacePublisher;
    private readonly FormVoiceCommandFieldCoordinator _fieldCoordinator;
    private readonly FormVoiceCommandSessionResultFactory _resultFactory;
    private readonly ILogger<FormVoiceCommandSessionRunner> _logger;

    public FormVoiceCommandSessionRunner(
        FormVoiceCommandSessionLifecycle sessionLifecycle,
        FormVoiceCommandSessionSurfacePublisher surfacePublisher,
        FormVoiceCommandFieldCoordinator fieldCoordinator,
        FormVoiceCommandSessionResultFactory resultFactory,
        ILogger<FormVoiceCommandSessionRunner> logger)
    {
        _sessionLifecycle = sessionLifecycle ?? throw new ArgumentNullException(nameof(sessionLifecycle));
        _surfacePublisher = surfacePublisher ?? throw new ArgumentNullException(nameof(surfacePublisher));
        _fieldCoordinator = fieldCoordinator ?? throw new ArgumentNullException(nameof(fieldCoordinator));
        _resultFactory = resultFactory ?? throw new ArgumentNullException(nameof(resultFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<VoiceCommandDialogResult> RunAsync(FormVoiceCommandContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var (session, earlyResult) = await _sessionLifecycle.StartAsync(context, cancellationToken).ConfigureAwait(false);
        if (earlyResult is not null)
        {
            return earlyResult;
        }

        return await RunSessionDialogAsync(context, session!, cancellationToken).ConfigureAwait(false);
    }

    private async Task<VoiceCommandDialogResult> RunSessionDialogAsync(
        FormVoiceCommandContext context, EvaluationSession session, CancellationToken cancellationToken)
    {
        IFormDialogRuntime? runtime = null;
        FormVoiceCommandContext? sessionContext = null;
        var runResult = FormVoiceCommandSessionRunResult.Abandoned();
        var wasPaused = false;
        var technicalFailure = false;
        var publishTerminal = false;
        FormVoiceCommandStateTracker? stateTracker = null;
        FormSurfacePublicationSession? publication = null;
        (ParticipantTaskTerminationClassification TerminationClassification, EvaluationSessionAcceptance? Acceptance) completion;

        try
        {
            runtime = _sessionLifecycle.CreateRuntime(context, session);
            var formProjection = _surfacePublisher.BuildProjection(context);
            sessionContext = context with { FormProjection = formProjection };
            publication = _surfacePublisher.BeginSession();
            stateTracker = _sessionLifecycle.CreateStateTracker(session);
            runResult = await _fieldCoordinator.RunAsync(
                    sessionContext,
                    runtime,
                    session,
                    stateTracker,
                    formProjection,
                    publication,
                    cancellationToken)
                .ConfigureAwait(false);
            publishTerminal = runResult.DialogResult?.IsSilentInputRequested != true;
        }
        catch (FormContractPolicyInvalidException)
        {
            _surfacePublisher.Stop();
            throw;
        }
        catch (VoiceInputPausedException)
        {
            wasPaused = true;
            _surfacePublisher.Stop();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Verbleibende Ausnahmen außer Abbruchausnahmen als technischen Sitzungsfehler
            // behandeln. Die Diagnose hält Ausnahmedaten und letzten Dialogzustand fest.
            // Dieser Fangpfad ist nicht auf zuvor als unbekannt klassifizierte Fehler begrenzt.
            _logger.LogError(
                ex,
                "Voice command form dialog abandoned by the session catch-all. ExceptionType={ExceptionType}, Message={ExceptionMessage}, MicroState={MicroState}, TelemetryState={TelemetryState}.",
                ex.GetType().FullName,
                ex.Message,
                stateTracker?.CurrentMicroState ?? "<none>",
                stateTracker?.CurrentTelemetryState ?? "<none>");
            runResult = FormVoiceCommandSessionRunResult.Abandoned();
            technicalFailure = true;
            if (publication is not null && runtime is not null && sessionContext?.FormProjection is not null)
            {
                publishTerminal = true;
            }
            else
            {
                _surfacePublisher.Stop();
            }
        }
        finally
        {
            completion = await _sessionLifecycle
                .EndAndAwaitAcceptanceAsync(session, runtime, runResult, technicalFailure, context.IsoCode)
                .ConfigureAwait(false);
        }

        await _sessionLifecycle
            .CommitAndAnnounceAsync(context, completion.TerminationClassification, completion.Acceptance)
            .ConfigureAwait(false);
        await _surfacePublisher.EndSessionAsync(publication, sessionContext, runtime, runResult.SurfaceStage, publishTerminal)
            .ConfigureAwait(false);

        var finalValues = runtime is null
            ? ImmutableDictionary<string, string>.Empty
            : (await runtime.GetValuesSnapshotAsync().ConfigureAwait(false))
                .ToImmutableDictionary(StringComparer.Ordinal);
        return wasPaused
            ? _resultFactory.CreatePaused(context, finalValues)
            : _resultFactory.Create(context, runResult, finalValues);
    }
}
