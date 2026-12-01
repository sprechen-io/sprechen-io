using System.Runtime.ExceptionServices;

namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal sealed class FakeJsRuntime : ForwardingJsRuntime
{
    private readonly ConfiguredJsResults _results = new();
    private readonly Dictionary<string, Exception> _exceptions = new(StringComparer.Ordinal);

    public void SetResult<TValue>(string identifier, TValue value)
        => _results.SetResult(identifier, value);

    public void SetVoidResult(string identifier)
    {
        _results.SetResult(identifier, null);
        _exceptions.Remove(identifier);
    }

    public void SetException(string identifier, Exception exception)
    {
        ConfiguredJsResults.ValidateIdentifier(identifier);
        ArgumentNullException.ThrowIfNull(exception);

        _exceptions[identifier] = exception;
        _results.Remove(identifier);
    }

    public override ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        ConfiguredJsResults.ValidateIdentifier(identifier);

        if (_exceptions.TryGetValue(identifier, out var exception))
        {
            ExceptionDispatchInfo.Capture(exception).Throw();
        }

        return ValueTask.FromResult(_results.GetResult<TValue>(identifier));
    }
}
