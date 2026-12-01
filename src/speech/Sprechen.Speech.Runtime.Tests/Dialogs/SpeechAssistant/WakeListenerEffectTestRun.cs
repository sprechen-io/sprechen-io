using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal sealed class WakeListenerEffectTestRun
{
    private readonly SpeechAssistantContext _context;
    private readonly IEventDispatcher<SpeechAssistantEvent> _dispatcher;

    internal WakeListenerEffectTestRun(
        ISpeechInputClient speechClient,
        IWakeWordProvider wakeWordProvider,
        IEarconPlayer earconPlayer)
    {
        _context = new WakeWordEffectScenario(speechClient, wakeWordProvider)
            .CreateContext(speechAssistantTrace: Trace, earconPlayer: earconPlayer);
        _dispatcher = RecordedWakeDispatch.RecordEvents(DispatchedEvents).Object;
    }

    internal RecordingSpeechAssistantTrace Trace { get; } = new();
    internal List<SpeechAssistantEvent> DispatchedEvents { get; } = [];

    internal Task StartListening(CancellationToken cancellationToken)
        => new ListenForWakeWordEffect("de").ExecuteAsync(_context, _dispatcher, cancellationToken).AsTask();
}
