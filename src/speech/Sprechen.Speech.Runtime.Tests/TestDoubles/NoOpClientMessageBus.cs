namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal sealed class NoOpClientMessageBus : IClientMessageBus
{
    public NoOpClientMessageBus()
    {
        Signals = new ClientMessageBusSpeechInteractionSignals(this);
    }

    public ISpeechInteractionSignals Signals { get; }

    public ValueTask PublishAsync<TMessage>(TMessage message) where TMessage : notnull => ValueTask.CompletedTask;

    public IDisposable Subscribe<TMessage>(Func<TMessage, ValueTask> handler) where TMessage : notnull
    {
        ArgumentNullException.ThrowIfNull(handler);
        return NoOpDisposable.Instance;
    }
}
