namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal sealed class MicrophoneCallHistory<T>
{
    private readonly List<T> _calls = [];

    public void Add(T call)
    {
        lock (_calls)
        {
            _calls.Add(call);
        }
    }

    public T[] Snapshot()
    {
        lock (_calls)
        {
            return [.. _calls];
        }
    }
}
