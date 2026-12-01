using Sprechen.MdaComposer.SchemaEngine;

namespace Sprechen.MdaComposer.SchemaEngine.Tests;

public sealed class SchemaUniqueItemsTests
{
    private const string UniqueArraySchema = """
        {
          "type": "array",
          "uniqueItems": true,
          "items": { "type": "string" }
        }
        """;

    [Fact]
    public void UniqueItems_True_DuplicatesReported()
    {
        var errors = SchemaValidationTestSetup.Validate(
            "unique.schema.json", UniqueArraySchema, """["alpha", "beta", "alpha"]""");

        Assert.Contains(errors, IsDuplicateAtThirdItem);
    }

    [Fact]
    public void UniqueItems_True_AllUnique_NoError()
    {
        var errors = SchemaValidationTestSetup.Validate(
            "unique.schema.json", UniqueArraySchema, """["alpha", "beta", "gamma"]""");

        Assert.DoesNotContain(errors, IsDuplicate);
    }

    [Fact]
    public void UniqueItems_False_DuplicatesAllowed()
    {
        const string schema = """
            {
              "type": "array",
              "uniqueItems": false,
              "items": { "type": "string" }
            }
            """;
        var errors = SchemaValidationTestSetup.Validate(
            "dup.schema.json", schema, """["a", "a"]""");

        Assert.DoesNotContain(errors, IsDuplicate);
    }

    [Fact]
    public void UniqueItems_NotSet_DuplicatesAllowed()
    {
        const string schema = """
            {
              "type": "array",
              "items": { "type": "string" }
            }
            """;
        var errors = SchemaValidationTestSetup.Validate(
            "default.schema.json", schema, """["a", "a"]""");

        Assert.DoesNotContain(errors, IsDuplicate);
    }

    [Fact]
    public void UniqueItems_True_StructuralEqualityOnObjects()
    {
        const string schema = """
            {
              "type": "array",
              "uniqueItems": true,
              "items": { "type": "object" }
            }
            """;
        var errors = SchemaValidationTestSetup.Validate(
            "objects.schema.json", schema, """[{"x":1}, {"x":2}, {"x":1}]""");

        Assert.Contains(errors, IsDuplicateAtThirdItem);
    }

    private static bool IsDuplicateAtThirdItem(ValidationError error) =>
        error.Path == "$[2]" && IsDuplicate(error);

    private static bool IsDuplicate(ValidationError error) =>
        error.Message.Contains("Doppeltes", StringComparison.OrdinalIgnoreCase);
}
