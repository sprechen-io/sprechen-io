using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.State;

namespace Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

/// <summary>
/// Startet nach dem Sitzungseinstieg den Dialoghost und steuert den laufenden Assistenten.
/// </summary>
internal sealed class SpeechAssistantService : ISpeechAssistantService, ISpeechAssistantSilentInputController, IAsyncDisposable
{
    private readonly SpeechAssistantContext _context;
    private readonly SpeechAssistantLifecycle _lifecycle;
    private readonly SpeechAssistantSessionEntry _sessionEntry;
    private readonly SpeechAssistantVoiceInputToggle _voiceInputToggle;
    private readonly SpeechAssistantSilentInputActions _silentInput;

    private SpeechAssistantState _lastKnownState = SpeechAssistantState.Initial;

    public SpeechAssistantService(SpeechAssistantContext context)
        : this(context, DialogHostFactory.Create<SpeechAssistantEvent>)
    {
    }

    internal SpeechAssistantService(
        SpeechAssistantContext context,
        Func<IDialogHost<SpeechAssistantEvent>> hostFactory)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _lifecycle = new SpeechAssistantLifecycle(
            _context,
            hostFactory ?? throw new ArgumentNullException(nameof(hostFactory)),
            UpdateLastKnownState,
            ResetRuntimeState);
        _sessionEntry = new SpeechAssistantSessionEntry(_context);
        _voiceInputToggle = new SpeechAssistantVoiceInputToggle(
            _context,
            _lifecycle,
            () => Volatile.Read(ref _lastKnownState),
            state => Volatile.Write(ref _lastKnownState, state));
        _silentInput = new SpeechAssistantSilentInputActions(_lifecycle);
    }

    public async ValueTask<SpeechAssistantStartOutcome> StartAsync(CancellationToken cancellationToken)
    {
        _lifecycle.ThrowIfDisposed();

        var preparedSession = await _sessionEntry.PrepareAsync(cancellationToken).ConfigureAwait(false);
        if (preparedSession is null)
        {
            return SpeechAssistantStartOutcome.CancelledAtEntry;
        }

        var host = await _lifecycle.EnsureStartedAsync(cancellationToken).ConfigureAwait(false);
        if (preparedSession.StudySession is { } studySession)
        {
            await host.DispatchToActiveAsync(
                    new SpeechAssistantStudySessionBoundEvent(studySession),
                    DispatchMode.Interrupt,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        await host.DispatchToActiveAsync(
                new SpeechAssistantLanguageSelectedEvent(preparedSession.SelectedIsoCode),
                DispatchMode.Interrupt,
                cancellationToken)
            .ConfigureAwait(false);
        return SpeechAssistantStartOutcome.SessionStarted;
    }

    public async ValueTask HandleSpeechCapturePressAsync(CancellationToken cancellationToken)
    {
        _ = await ToggleVoiceInputAsync(cancellationToken).ConfigureAwait(false);
    }

    public ValueTask<SpeechAssistantActivationState> ToggleVoiceInputAsync(CancellationToken cancellationToken)
        => _voiceInputToggle.ToggleAsync(cancellationToken);

    public ValueTask StopAsync(CancellationToken cancellationToken)
        => _lifecycle.StopAsync(cancellationToken);

    public ValueTask EnterAsync(
        SpeechAssistantSilentInputSnapshotIdentity expected,
        CancellationToken cancellationToken)
        => _silentInput.EnterAsync(expected, cancellationToken);

    public ValueTask SubmitAsync(
        SpeechAssistantSilentInputSnapshotIdentity expected,
        string value,
        CancellationToken cancellationToken)
        => _silentInput.SubmitAsync(expected, value, cancellationToken);

    public ValueTask ClearAsync(
        SpeechAssistantSilentInputSnapshotIdentity expected,
        CancellationToken cancellationToken)
        => _silentInput.ClearAsync(expected, cancellationToken);

    public ValueTask CancelAsync(
        SpeechAssistantSilentInputSnapshotIdentity expected,
        CancellationToken cancellationToken)
        => _silentInput.CancelAsync(expected, cancellationToken);

    public ValueTask DisposeAsync()
        => _lifecycle.DisposeAsync();

    private void ResetRuntimeState()
        => Volatile.Write(ref _lastKnownState, SpeechAssistantState.Initial);

    private void UpdateLastKnownState(SpeechAssistantState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var previousState = Volatile.Read(ref _lastKnownState);
        Volatile.Write(ref _lastKnownState, state);
        SpeechAssistantTraceFaultObserver.Observe(
            TraceStateTransitionAsync(previousState, state),
            _context.InteractionDependencies.Logger);
    }

    private ValueTask TraceStateTransitionAsync(
        SpeechAssistantState previousState,
        SpeechAssistantState nextState)
    {
        ArgumentNullException.ThrowIfNull(previousState);
        ArgumentNullException.ThrowIfNull(nextState);

        var correlationId = string.IsNullOrWhiteSpace(nextState.CorrelationId)
            ? previousState.CorrelationId
            : nextState.CorrelationId;

        return _context.InteractionDependencies.SpeechAssistantTrace.WriteIfConfiguredAsync(
            correlationId,
            SpeechAssistantTraceScope.Reducer,
            SpeechAssistantTraceLevel.Information,
            $"State transition phase={previousState.Phase}->{nextState.Phase} dialog={previousState.ActiveDialog?.ToString() ?? "<none>"}->{nextState.ActiveDialog?.ToString() ?? "<none>"}",
            SpeechAssistantTerminalCancellation.ForRequiredTerminalWork());
    }
}
