using Microsoft.JSInterop;

namespace Sprechen.Speech.App.BrowserInfrastructure.Services;

/// <summary>
/// Kapselt die Browserpersistenz der Spracheinstellungen, damit eine ausgefallene
/// JavaScript-Speicheranbindung Sitzungsstart und Einstellungsanzeige nicht unterbricht.
/// </summary>
internal sealed class UserLanguageSettingsStore(IJSRuntime jsRuntime) : IUserLanguageSettingsStore
{
    private const string GetIdentifier = "userLanguageSettings.get";
    private const string SetIdentifier = "userLanguageSettings.set";
    private const string SetEntryOfferHeardIdentifier = "userLanguageSettings.setEntryOfferHeard";

    private static readonly UserLanguageSettings EmptySettings = new(null, null);

    private readonly IJSRuntime _jsRuntime = jsRuntime ?? throw new ArgumentNullException(nameof(jsRuntime));

    public ValueTask<UserLanguageSettings> GetAsync(CancellationToken cancellationToken)
        => OptionalBrowserInterop.TryInvokeAsync(_jsRuntime, GetIdentifier, EmptySettings, cancellationToken);

    public ValueTask SetAsync(UserLanguageSettings settings, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return OptionalBrowserInterop.TryInvokeVoidAsync(_jsRuntime, SetIdentifier, cancellationToken, settings);
    }

    public ValueTask SetEntryOfferHeardAsync(string isoCode, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(isoCode);

        // Das einzelne Feld wird direkt im Browserdatensatz ergänzt. C# liest vorher nicht,
        // damit eine fehlgeschlagene Abfrage keine übrigen Einstellungen überschreiben kann.
        return OptionalBrowserInterop.TryInvokeVoidAsync(_jsRuntime, SetEntryOfferHeardIdentifier, cancellationToken, isoCode);
    }
}
