using System.Collections.Concurrent;

namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal sealed class SynchronousClientMessageBus : IClientMessageBus
{
    private readonly ConcurrentDictionary<Type, ConcurrentBag<Func<object, ValueTask>>> _topics = new();

    public SynchronousClientMessageBus()
    {
        Signals = new ClientMessageBusSpeechInteractionSignals(this);
    }

    public ISpeechInteractionSignals Signals { get; }

    public ValueTask PublishAsync<TMessage>(TMessage message) where TMessage : notnull
    {
        if (!_topics.TryGetValue(typeof(TMessage), out var handlers))
        {
            return ValueTask.CompletedTask;
        }

        return PublishCoreAsync(message, handlers);
    }

    public IDisposable Subscribe<TMessage>(Func<TMessage, ValueTask> handler) where TMessage : notnull
    {
        ArgumentNullException.ThrowIfNull(handler);

        var handlers = _topics.GetOrAdd(typeof(TMessage), static _ => new ConcurrentBag<Func<object, ValueTask>>());
        handlers.Add(msg => handler((TMessage)msg));
        return NoOpDisposable.Instance;
    }

    private static async ValueTask PublishCoreAsync(object message, ConcurrentBag<Func<object, ValueTask>> handlers)
    {
        foreach (var handler in handlers)
        {
            await handler(message);
        }
    }
}
