using Microsoft.AspNetCore.Components;

namespace Sprechen.Speech.Runtime.Tests.TestDoubles;

internal sealed class FixedTestNavigation : NavigationManager
{
    public FixedTestNavigation(string baseUri)
        : this(baseUri, baseUri)
    {
    }

    public FixedTestNavigation(string baseUri, string uri)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUri);
        ArgumentException.ThrowIfNullOrWhiteSpace(uri);
        Initialize(baseUri, uri);
    }

    protected override void NavigateToCore(string uri, NavigationOptions options)
    {
    }
}
