namespace Sprechen.Mda.Contracts.V1.FormSurfaces;

/// <summary>
/// Eingabehinweise und zulässige Werte für ein Formularfeld.
/// </summary>
public readonly record struct FormSurfaceFieldInputRules
{
    /// <summary>Eingabemodus aus der Formularprojektion.</summary>
    public string? InputMode { get; init; }
    /// <summary>Hinweis für die automatische Vervollständigung im Browser.</summary>
    public string? Autocomplete { get; init; }
    /// <summary>Geordnete Beispiele, die das Feld beim Aufbau kopiert.</summary>
    public IReadOnlyList<string>? Examples { get; init; }

    /// <summary>Gibt an, ob das Feld einen Wert benötigt.</summary>
    public bool Required { get; init; }
    /// <summary>Geordnete Auswahloptionen, die das Feld beim Aufbau kopiert.</summary>
    public IReadOnlyList<FormSurfaceOption>? Options { get; init; }
    /// <summary>Kleinste gültige Länge einer Texteingabe.</summary>
    public int? MinLength { get; init; }
    /// <summary>Größte gültige Länge einer Texteingabe.</summary>
    public int? MaxLength { get; init; }
    /// <summary>Muster für gültige Texteingaben.</summary>
    public string? Pattern { get; init; }
    /// <summary>Textdarstellung der wirksamen Untergrenze.</summary>
    public string? Min { get; init; }
    /// <summary>Textdarstellung der wirksamen Obergrenze.</summary>
    public string? Max { get; init; }
}
