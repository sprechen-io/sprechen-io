using Microsoft.JSInterop;
using Sprechen.Speech.TestDoubles;

namespace Sprechen.Voice.App.Tests.Testing;

internal sealed class FakeJsRuntime : IJSRuntime
{
    private readonly ConfiguredJsResults _results = new();

    public void SetResult<TValue>(string identifier, TValue value)
        => _results.SetResult(identifier, value);

    public void SetVoidResult(string identifier)
        => _results.SetResult(identifier, null);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        ConfiguredJsResults.ValidateIdentifier(identifier);
        return ValueTask.FromResult(_results.GetResult<TValue>(identifier));
    }
}
