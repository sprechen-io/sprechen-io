namespace Sprechen.Mda.Contracts.Generator;

/// <summary>
/// Ordnet den zu erzeugenden Vertragstypen Schema, Namensraum und Ausgabepfad zu und legt damit den Generierungsumfang fest.
/// </summary>
internal static class SchemaContractGenerationTargets
{
    private const string ApplicationSelectionDialogSchema = "application-selection-dialog.schema.json";
    private const string FormsCatalogSchema = "forms-catalog.schema.json";
    private const string FormContractSchema = "form-contract.schema.json";
    private const string FieldDefinitionsSchema = "field-definitions.schema.json";
    private const string VariableDefinitionsSchema = "variable-definitions.schema.json";
    private const string StatusAnnouncementSchema = "status-announcement.schema.json";

    private const string Catalog = "Catalog";
    private const string FormContracts = "FormContracts";
    private const string Fields = "Fields";
    private const string Variables = "Variables";
    private const string Status = "Status";

    internal static readonly (string SchemaFile, string? DefinitionName, string Namespace, string TypeName, string OutputPath)[] All =
    [
        Target(ApplicationSelectionDialogSchema, Catalog, null, "ApplicationSelectionDialog"),
        .. Definitions(ApplicationSelectionDialogSchema, Catalog,
            "CatalogVoicePrompt",
            "CatalogVoiceIntent",
            "CatalogVoiceNumberWord",
            "VoiceDialogSettings",
            "FormDescriptor",
            "ApplicationDescriptor"),
        Target("application-selection-dialog-profile.schema.json", Catalog, null, "ApplicationSelectionDialogProfile"),

        Target(FormsCatalogSchema, Catalog, null, "FormsCatalogDocument"),
        .. Definitions(FormsCatalogSchema, Catalog,
            "ApplicationSelectionDialogReference",
            "ApplicationSelectionDialogProfileReference",
            "ApplicationDescriptorDocument"),

        .. Definitions("privacy-policy.schema.json", FormContracts, "SensitiveDataPolicy"),
        Target(FormContractSchema, FormContracts, null, "FormContractDocument"),
        .. Definitions(FormContractSchema, FormContracts,
            "TraceInfo",
            "FieldDefinitionsReference",
            "FieldGroupDefinition",
            "FormFieldBindingDefinition",
            "FormVariableBindingDefinition"),
        Target(FormContractSchema, FormContracts, "ContractProjections", "ContractProjectionsDocument"),
        Target(FormContractSchema, FormContracts, "VoiceProjection", "VoiceProjectionDocument"),
        .. Definitions(FormContractSchema, FormContracts,
            "VoiceHintsDefinition",
            "VoicePrompt",
            "VoiceIntent",
            "SynonymSet",
            "GlobalCommandDefinition",
            "HtmlProjection",
            "RuleDefinition"),

        Target(FieldDefinitionsSchema, Fields, null, "FieldDefinitions"),
        .. Definitions(FieldDefinitionsSchema, Fields, "ReusableFieldDefinition"),
        .. Definitions(FieldDefinitionsSchema, FormContracts,
            "FieldProjections",
            "FieldHtmlProjection",
            "FieldVoiceProjection",
            "FieldPresentationHints"),

        .. Definitions(FormContractSchema, Variables, "VariableDefinitionsReference"),
        Target(VariableDefinitionsSchema, Variables, null, "VariableDefinitions"),
        .. Definitions(VariableDefinitionsSchema, Variables, "ReusableVariableDefinition"),

        Target(StatusAnnouncementSchema, Status, null, "StatusAnnouncement"),
        .. Definitions(StatusAnnouncementSchema, Status,
            "NavigationPosition",
            "CompletionProgress",
            "ProgressDimension"),
    ];

    private static IEnumerable<(string SchemaFile, string? DefinitionName, string Namespace, string TypeName, string OutputPath)> Definitions(
        string schemaFile,
        string area,
        params string[] typeNames) =>
        typeNames.Select(typeName => Target(schemaFile, area, typeName, typeName));

    private static (string SchemaFile, string? DefinitionName, string Namespace, string TypeName, string OutputPath) Target(
        string schemaFile,
        string area,
        string? definitionName,
        string typeName) =>
        (
            schemaFile,
            definitionName,
            $"Sprechen.Mda.Contracts.V1.{area}",
            typeName,
            Path.Combine("src", "mda", "Sprechen.Mda.Contracts", "V1", "Generated", area, $"{typeName}.cs")
        );
}
