using System.Text.Json.Nodes;

namespace Sprechen.MdaComposer.SchemaEngine.Tests;

[Collection(nameof(SchemaValidatorTests))]
public sealed class SchemaValidatorNumberTests
{
    private readonly SchemaValidator _validator = new();

    [Fact]
    public void Integer_below_minimum_reports_error()
    {
        var schema = new SchemaNode
        {
            Name = "age",
            Type = SchemaNodeType.Integer,
            Minimum = 0,
        };

        var doc = JsonValue.Create(-1);

        var errors = _validator.Validate(schema, doc);

        Assert.Single(errors);
    }

    [Fact]
    public void Integer_above_maximum_reports_error()
    {
        var schema = new SchemaNode
        {
            Name = "age",
            Type = SchemaNodeType.Integer,
            Maximum = 150,
        };

        var doc = JsonValue.Create(200);

        var errors = _validator.Validate(schema, doc);

        Assert.Single(errors);
    }

    [Fact]
    public void Number_within_range_passes()
    {
        var schema = new SchemaNode
        {
            Name = "price",
            Type = SchemaNodeType.Number,
            Minimum = 0.0,
            Maximum = 1000.0,
        };

        var doc = JsonValue.Create(42.5);

        var errors = _validator.Validate(schema, doc);

        Assert.Empty(errors);
    }
}
