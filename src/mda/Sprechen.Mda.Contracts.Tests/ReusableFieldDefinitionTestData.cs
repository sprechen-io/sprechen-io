using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Fields;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.Mda.Contracts.Tests;

internal static class ReusableFieldDefinitionTestData
{
    internal static FieldDefinitions CreateCatalog(
        ReusableFieldDefinition definition,
        bool strictLocalization,
        params string[] supportedLanguages) => new()
    {
        SchemaVersion = "1",
        CatalogVersion = "1",
        FieldDefinitionsId = "sample.shared.fields",
        SupportedLanguages = [.. supportedLanguages],
        StrictLocalization = strictLocalization,
        Definitions = [definition]
    };

    internal static FormFieldBindingDefinition CreateSharedEmailBinding() => new()
    {
        FieldId = FieldId.From("localEmailField"),
        VariableId = VariableId.From("emailVar"),
        FieldDefinitionId = "sharedEmailField"
    };

    internal static ReusableFieldDefinition CreateSharedEmailField()
    {
        var field = CreateField("sharedEmailField", "E-Mail");
        field.FieldConstraints =
        [
            CreateRequiredConstraint(
                "required-email",
                FieldId.From("sharedEmailField"),
                "E-Mail ist erforderlich.")
        ];
        return field;
    }

    internal static ReusableFieldDefinition CreateField(string definitionId, string label) => new()
    {
        FieldDefinitionId = definitionId,
        Label = new LocalizedText { ["de"] = label },
        Editability = FieldEditability.UserEditable
    };

    internal static ConstraintDefinition CreateRequiredConstraint(
        string constraintId,
        FieldId targetFieldId,
        string message) => new()
    {
        ConstraintId = constraintId,
        Target = new ConstraintTargetRef { Kind = "field", FieldId = targetFieldId },
        Severity = ConstraintSeverity.Error,
        Code = "E_REQUIRED",
        Message = new LocalizedText { ["de"] = message },
        Kind = ConstraintKind.Required
    };
}
