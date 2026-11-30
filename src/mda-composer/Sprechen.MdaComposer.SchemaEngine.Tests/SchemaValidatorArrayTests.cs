using System.Text.Json.Nodes;

namespace Sprechen.MdaComposer.SchemaEngine.Tests;

[Collection(nameof(SchemaValidatorTests))]
public sealed class SchemaValidatorArrayTests
{
    private readonly SchemaValidator _validator = new();

    [Fact]
    public void Array_below_minItems_reports_error()
    {
        var schema = new SchemaNode
        {
            Name = "items",
            Type = SchemaNodeType.Array,
            MinItems = 2,
            Items = new SchemaNode { Name = "(items)", Type = SchemaNodeType.String },
        };

        var doc = new JsonArray(JsonValue.Create("one"));

        var errors = _validator.Validate(schema, doc);

        Assert.Single(errors);
        Assert.Contains("2", errors[0].Message);
    }

    [Fact]
    public void Array_above_maxItems_reports_error()
    {
        var schema = new SchemaNode
        {
            Name = "items",
            Type = SchemaNodeType.Array,
            MaxItems = 1,
            Items = new SchemaNode { Name = "(items)", Type = SchemaNodeType.String },
        };

        var doc = new JsonArray(JsonValue.Create("a"), JsonValue.Create("b"));

        var errors = _validator.Validate(schema, doc);

        Assert.Single(errors);
    }

    [Fact]
    public void Array_items_validated_recursively()
    {
        var schema = new SchemaNode
        {
            Name = "tags",
            Type = SchemaNodeType.Array,
            Items = new SchemaNode { Name = "(items)", Type = SchemaNodeType.String, MinLength = 1 },
        };

        var doc = new JsonArray(JsonValue.Create("ok"), JsonValue.Create(""));

        var errors = _validator.Validate(schema, doc);

        Assert.Single(errors);
        Assert.Contains("[1]", errors[0].Path);
    }
}
