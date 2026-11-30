using System.Text.Json.Nodes;

namespace Sprechen.MdaComposer.SchemaEngine.Tests;

[Collection(nameof(SchemaValidatorTests))]
public sealed class SchemaValidatorTests
{
    private readonly SchemaValidator _validator = new();

    [Fact]
    public void Type_mismatch_object_expected_reports_error()
    {
        var schema = new SchemaNode
        {
            Name = "(root)",
            Type = SchemaNodeType.Object,
            Properties = [],
        };

        var doc = JsonValue.Create("not-an-object");

        var errors = _validator.Validate(schema, doc);

        Assert.Single(errors);
        Assert.Contains("Objekt", errors[0].Message);
    }

    [Fact]
    public void OneOf_matching_first_variant_passes()
    {
        var schema = new SchemaNode
        {
            Name = "val",
            Type = SchemaNodeType.OneOf,
            OneOf =
            [
                new SchemaNode { Name = "(option1)", Type = SchemaNodeType.String },
                new SchemaNode { Name = "(option2)", Type = SchemaNodeType.Integer },
            ],
        };

        var doc = JsonValue.Create("text");

        var errors = _validator.Validate(schema, doc);

        Assert.Empty(errors);
    }

    [Fact]
    public void Null_document_for_required_field_reports_error()
    {
        var schema = new SchemaNode
        {
            Name = "field",
            Type = SchemaNodeType.String,
            IsRequired = true,
        };

        var errors = _validator.Validate(schema, null);

        Assert.Single(errors);
        Assert.Contains("Pflichtfeld", errors[0].Message);
    }

    [Fact]
    public void Null_document_for_optional_field_passes()
    {
        var schema = new SchemaNode
        {
            Name = "field",
            Type = SchemaNodeType.String,
            IsRequired = false,
        };

        var errors = _validator.Validate(schema, null);

        Assert.Empty(errors);
    }
}
