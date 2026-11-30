using Sprechen.MdaComposer.SchemaEngine;

namespace Sprechen.MdaComposer.SchemaEngine.Tests;

public sealed class SchemaNotKeywordTests
{
    [Fact]
    public void Not_SubSchemaMatches_AddsError()
    {
        const string schema = """
            {
              "type": "object",
              "properties": { "value": { "not": { "type": "string" } } }
            }
            """;
        var errors = SchemaValidationTestSetup.Validate(
            "not.schema.json", schema, """{ "value": "i am a string" }""");

        Assert.Contains(errors, IsNotIssueAtValue);
    }

    [Fact]
    public void Not_SubSchemaDoesNotMatch_NoError()
    {
        const string schema = """
            {
              "type": "object",
              "properties": { "value": { "not": { "type": "string", "enum": ["forbidden-a", "forbidden-b"] } } }
            }
            """;
        var errors = SchemaValidationTestSetup.Validate(
            "not.schema.json", schema, """{ "value": "allowed-c" }""");

        Assert.DoesNotContain(errors, IsNotIssueAtValue);
    }

    [Fact]
    public void Not_AnyNonNullPattern_RejectsNull()
    {
        const string schema = """
            {
              "type": "object",
              "properties": { "anyNonNull": { "not": { "type": "null" } } }
            }
            """;
        var errors = SchemaValidationTestSetup.Validate(
            "anynonnull.schema.json", schema, """{ "anyNonNull": null }""");

        Assert.NotEmpty(errors);
    }

    private static bool IsNotIssueAtValue(ValidationError error) =>
        error.Path == "$.value" && error.Message.Contains("not", StringComparison.OrdinalIgnoreCase);
}
