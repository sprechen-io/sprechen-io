using Microsoft.JSInterop;

namespace Sprechen.Speech.App.BrowserInfrastructure.Services;

internal static class OptionalBrowserInterop
{
    internal static async ValueTask<T> TryInvokeAsync<T>(
        IJSRuntime jsRuntime,
        string identifier,
        T fallbackValue,
        CancellationToken cancellationToken,
        params object?[] args)
    {
        try
        {
            return await jsRuntime.InvokeAsync<T>(identifier, cancellationToken, args).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException)
        {
            return fallbackValue;
        }
    }

    internal static async ValueTask TryInvokeVoidAsync(
        IJSRuntime jsRuntime,
        string identifier,
        CancellationToken cancellationToken,
        params object?[] args)
    {
        try
        {
            await jsRuntime.InvokeVoidAsync(identifier, cancellationToken, args).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException)
        {
            // Fehlgeschlagene optionale Browseraufrufe dürfen den Anwendungsablauf nicht unterbrechen.
        }
    }
}
