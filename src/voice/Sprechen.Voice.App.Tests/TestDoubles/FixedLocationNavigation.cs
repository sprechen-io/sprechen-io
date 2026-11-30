using Microsoft.AspNetCore.Components;

namespace Sprechen.Voice.App.Tests.TestDoubles;

internal sealed class FixedLocationNavigation : NavigationManager
{
    public FixedLocationNavigation(string baseUri)
        : this(baseUri, baseUri)
    {
    }

    public FixedLocationNavigation(string baseUri, string uri)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUri);
        ArgumentException.ThrowIfNullOrWhiteSpace(uri);
        Initialize(baseUri, uri);
    }

    protected override void NavigateToCore(string uri, NavigationOptions options)
    {
    }
}
