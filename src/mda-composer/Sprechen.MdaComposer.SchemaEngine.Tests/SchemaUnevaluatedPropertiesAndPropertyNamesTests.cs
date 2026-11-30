using Sprechen.MdaComposer.SchemaEngine;

namespace Sprechen.MdaComposer.SchemaEngine.Tests;

public sealed class SchemaUnevaluatedPropertiesAndPropertyNamesTests
{
    [Fact]
    public void UnevaluatedProperties_False_UnknownPropertyIsError()
    {
        const string schema = """
            {
              "type": "object",
              "properties": { "x": { "type": "string" } },
              "unevaluatedProperties": false
            }
            """;
        var errors = SchemaValidationTestSetup.Validate(
            "strict.schema.json", schema, """{ "x": "ok", "extra": "bad" }""");

        Assert.Contains(errors, e =>
            e.Path == "$.extra"
            && IsError(e)
            && e.Message.Contains("extra", StringComparison.Ordinal));
    }

    [Fact]
    public void UnevaluatedProperties_NotSet_UnknownPropertyIsWarning()
    {
        const string schema = """
            {
              "type": "object",
              "properties": { "x": { "type": "string" } }
            }
            """;
        var errors = SchemaValidationTestSetup.Validate(
            "default.schema.json", schema, """{ "x": "ok", "extra": "tolerated" }""");

        Assert.Contains(errors, e =>
            e.Path == "$.extra"
            && e.Severity == ValidationSeverity.Warning);
    }

    [Fact]
    public void UnevaluatedProperties_False_KnownPropertiesAreFine()
    {
        const string schema = """
            {
              "type": "object",
              "properties": { "x": { "type": "string" } },
              "unevaluatedProperties": false
            }
            """;
        var errors = SchemaValidationTestSetup.Validate(
            "strict.schema.json", schema, """{ "x": "ok" }""");

        Assert.DoesNotContain(errors, IsError);
    }

    [Fact]
    public void PropertyNames_PatternRestriction_RejectsInvalidKeys()
    {
        const string schema = """
            {
              "type": "object",
              "additionalProperties": { "type": "string" },
              "propertyNames": { "type": "string", "pattern": "^[a-z]{2}$" }
            }
            """;
        var errors = SchemaValidationTestSetup.Validate(
            "languages.schema.json", schema, """
            { "de": "Deutsch", "INVALID-KEY": "x" }
            """);

        Assert.Contains(errors, e =>
            e.Path.Contains("INVALID-KEY", StringComparison.Ordinal)
            && IsError(e));
    }

    [Fact]
    public void PropertyNames_PatternRestriction_AcceptsValidKeys()
    {
        const string schema = """
            {
              "type": "object",
              "additionalProperties": { "type": "string" },
              "propertyNames": { "type": "string", "pattern": "^[a-z]{2}$" }
            }
            """;
        var errors = SchemaValidationTestSetup.Validate(
            "languages.schema.json", schema, """{ "de": "Deutsch", "en": "English" }""");

        Assert.DoesNotContain(errors, IsError);
    }

    [Fact]
    public void PropertyNames_NoSchemaDeclared_NoKeyValidation()
    {
        const string schema = """
            {
              "type": "object",
              "additionalProperties": { "type": "string" }
            }
            """;
        var node = SchemaValidationTestSetup.Compile("default.schema.json", schema);

        Assert.Null(node.PropertyNames);
    }

    private static bool IsError(ValidationError issue) => issue.Severity == ValidationSeverity.Error;
}
