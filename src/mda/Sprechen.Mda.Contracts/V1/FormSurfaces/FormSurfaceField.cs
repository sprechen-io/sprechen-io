using System.Text.Json.Serialization;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.Mda.Contracts.V1.FormSurfaces;

/// <summary>
/// Aufgelöste Darstellung eines Formularfelds mit Eingabe- und Validierungshinweisen.
/// </summary>
public sealed record FormSurfaceField
{
    [JsonPropertyName("fieldId")]
    public FieldId FieldId { get; init; }

    [JsonPropertyName("fieldGroupId")]
    public FieldGroupId FieldGroupId { get; init; }

    [JsonPropertyName("label")]
    public string Label { get; init; } = string.Empty;

    [JsonPropertyName("valueTypeKind")]
    public string ValueTypeKind { get; init; } = string.Empty;

    [JsonPropertyName("codeStyle")]
    public bool CodeStyle { get; init; }

    [JsonPropertyName("inputType")]
    public string InputType { get; init; } = string.Empty;

    [JsonPropertyName("required")]
    public bool Required { get; init; }

    [JsonPropertyName("isUserEditable")]
    public bool IsUserEditable { get; init; }

    /// <summary>
    /// Nur bei ausdrücklich als readOnly deklarierten Feldern true: Die Oberfläche
    /// zeigt dann ein Anzeigeelement mit role=note statt eines Eingabeelements.
    /// Für Computed und Unknown bleibt der Wert false.
    /// </summary>
    [JsonPropertyName("isReadOnlyDisplay")]
    public bool IsReadOnlyDisplay { get; init; }

    [JsonPropertyName("helpText")]
    public string? HelpText { get; init; }

    [JsonPropertyName("placeholder")]
    public string? Placeholder { get; init; }

    [JsonPropertyName("autocomplete")]
    public string? Autocomplete { get; init; }

    [JsonPropertyName("inputMode")]
    public string? InputMode { get; init; }

    [JsonPropertyName("pattern")]
    public string? Pattern { get; init; }

    [JsonPropertyName("minLength")]
    public int? MinLength { get; init; }

    [JsonPropertyName("maxLength")]
    public int? MaxLength { get; init; }

    [JsonPropertyName("min")]
    public string? Min { get; init; }

    [JsonPropertyName("max")]
    public string? Max { get; init; }

    [JsonPropertyName("options")]
    public List<FormSurfaceOption>? Options { get; init; }

    [JsonPropertyName("examples")]
    public List<string>? Examples { get; init; }

    [JsonPropertyName("accessibleDescription")]
    public string? AccessibleDescription { get; init; }

    [JsonPropertyName("variableId")]
    public VariableId VariableId { get; init; }

    public FormSurfaceField()
    {
    }

    public FormSurfaceField(
        FormSurfaceFieldIdentity identity,
        FormSurfaceFieldPresentation presentation,
        FormSurfaceFieldInputRules inputRules)
    {
        FieldId = string.IsNullOrWhiteSpace(identity.FieldId) ? default : FieldId.From(identity.FieldId);
        FieldGroupId = string.IsNullOrWhiteSpace(identity.FieldGroupId) ? default : FieldGroupId.From(identity.FieldGroupId);
        Label = presentation.Label ?? string.Empty;
        ValueTypeKind = presentation.ValueTypeKind ?? string.Empty;
        CodeStyle = presentation.CodeStyle;
        InputType = presentation.InputType ?? string.Empty;
        Required = inputRules.Required;
        IsUserEditable = presentation.IsUserEditable;
        HelpText = presentation.HelpText;
        Placeholder = presentation.Placeholder;
        Autocomplete = inputRules.Autocomplete;
        InputMode = inputRules.InputMode;
        Pattern = inputRules.Pattern;
        MinLength = inputRules.MinLength;
        MaxLength = inputRules.MaxLength;
        Min = inputRules.Min;
        Max = inputRules.Max;
        Options = inputRules.Options?.ToList();
        Examples = inputRules.Examples?.ToList();
        AccessibleDescription = presentation.AccessibleDescription;
        VariableId = string.IsNullOrWhiteSpace(identity.VariableId) ? default : VariableId.From(identity.VariableId);
        IsReadOnlyDisplay = presentation.IsReadOnlyDisplay;
    }
}
