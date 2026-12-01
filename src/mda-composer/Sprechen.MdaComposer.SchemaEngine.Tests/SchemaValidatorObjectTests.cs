using System.Text.Json.Nodes;

namespace Sprechen.MdaComposer.SchemaEngine.Tests;

[Collection(nameof(SchemaValidatorTests))]
public sealed class SchemaValidatorObjectTests
{
    private readonly SchemaValidator _validator = new();

    private static SchemaNode CreateObjectWithRequiredName() => new()
    {
        Name = "(root)",
        Type = SchemaNodeType.Object,
        Properties =
        [
            new SchemaNode { Name = "name", Type = SchemaNodeType.String, IsRequired = true },
        ],
    };

    [Fact]
    public void Valid_string_property_passes()
    {
        var schema = CreateObjectWithRequiredName();

        var doc = new JsonObject { ["name"] = "hello" };

        var errors = _validator.Validate(schema, doc);

        Assert.Empty(errors);
    }

    [Fact]
    public void Missing_required_property_reports_error()
    {
        var schema = CreateObjectWithRequiredName();

        var doc = new JsonObject();

        var errors = _validator.Validate(schema, doc);

        Assert.Single(errors);
        Assert.Contains("name", errors[0].Path);
        Assert.Equal(ValidationSeverity.Error, errors[0].Severity);
    }

    [Fact]
    public void Unknown_property_reports_warning()
    {
        var schema = new SchemaNode
        {
            Name = "(root)",
            Type = SchemaNodeType.Object,
            Properties =
            [
                new SchemaNode { Name = "name", Type = SchemaNodeType.String },
            ],
        };

        var doc = new JsonObject { ["name"] = "ok", ["extra"] = "surprise" };

        var errors = _validator.Validate(schema, doc);

        Assert.Single(errors);
        Assert.Equal(ValidationSeverity.Warning, errors[0].Severity);
        Assert.Contains("extra", errors[0].Message);
    }

    [Fact]
    public void Nested_object_validates_recursively()
    {
        var schema = new SchemaNode
        {
            Name = "(root)",
            Type = SchemaNodeType.Object,
            Properties =
            [
                new SchemaNode
                {
                    Name = "address",
                    Type = SchemaNodeType.Object,
                    IsRequired = true,
                    Properties =
                    [
                        new SchemaNode { Name = "city", Type = SchemaNodeType.String, IsRequired = true },
                    ],
                },
            ],
        };

        var doc = new JsonObject { ["address"] = new JsonObject() };

        var errors = _validator.Validate(schema, doc);

        Assert.Single(errors);
        Assert.Contains("city", errors[0].Path);
    }

    [Fact]
    public void Map_validates_values_against_additionalProperties_schema()
    {
        var schema = new SchemaNode
        {
            Name = "(root)",
            Type = SchemaNodeType.Object,
            IsMap = true,
            AdditionalProperties = new SchemaNode
            {
                Name = "(value)",
                Type = SchemaNodeType.Integer,
                Minimum = 0,
            },
        };

        var doc = new JsonObject { ["a"] = 5, ["b"] = -1 };

        var errors = _validator.Validate(schema, doc);

        Assert.Single(errors);
        Assert.Contains("b", errors[0].Path);
    }

    [Fact]
    public void MinProperties_violation_reports_error()
    {
        var schema = new SchemaNode
        {
            Name = "(root)",
            Type = SchemaNodeType.Object,
            Properties =
            [
                new SchemaNode { Name = "a", Type = SchemaNodeType.String },
                new SchemaNode { Name = "b", Type = SchemaNodeType.String },
                new SchemaNode { Name = "c", Type = SchemaNodeType.String },
            ],
            MinProperties = 2,
        };

        var doc = new JsonObject { ["a"] = "x" };

        var errors = _validator.Validate(schema, doc);

        Assert.Single(errors);
        Assert.Contains("2", errors[0].Message);
    }
}
