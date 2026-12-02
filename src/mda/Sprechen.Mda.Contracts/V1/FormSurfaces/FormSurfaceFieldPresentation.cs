namespace Sprechen.Mda.Contracts.V1.FormSurfaces;

/// <summary>
/// Beschriftung, Anzeigeart und Bedienbarkeit eines Formularfelds.
/// </summary>
public readonly record struct FormSurfaceFieldPresentation
{
    /// <summary>Beschriftung des Felds in der Oberflächensprache.</summary>
    public required string Label { get; init; }
    /// <summary>Vertragsart des Werts, auf die sich das Anzeigefeld bezieht.</summary>
    public required string ValueTypeKind { get; init; }
    /// <summary>Eingabeelement, das die Oberfläche für das Feld verwendet.</summary>
    public required string InputType { get; init; }
    /// <summary>Legt fest, ob der Wert in Code-Darstellung erscheint.</summary>
    public bool CodeStyle { get; init; }
    /// <summary>Gibt an, ob das Feld durch die Nutzerin bearbeitet werden kann.</summary>
    public bool IsUserEditable { get; init; }
    /// <summary>Gibt an, ob ein ausdrücklich schreibgeschütztes Feld als Anzeige erscheint.</summary>
    public bool IsReadOnlyDisplay { get; init; }
    /// <summary>Ergänzende Hinweise zum Feld.</summary>
    public string? HelpText { get; init; }
    /// <summary>Angezeigter Platzhalter für die leere Eingabe.</summary>
    public string? Placeholder { get; init; }
    /// <summary>Zusätzliche Beschreibung für assistive Technik.</summary>
    public string? AccessibleDescription { get; init; }
}
