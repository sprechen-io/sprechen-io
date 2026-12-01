using System.Text.Json.Nodes;

namespace Sprechen.MdaComposer.SchemaEngine.Tests;

[Collection(nameof(SchemaValidatorTests))]
public sealed class SchemaValidatorStringTests
{
    private readonly SchemaValidator _validator = new();

    private static SchemaNode CreateStatusSchema() => new()
    {
        Name = "status",
        Type = SchemaNodeType.String,
        EnumValues = ["active", "inactive"],
    };

    private static SchemaNode CreateEmailSchema() => new()
    {
        Name = "email",
        Type = SchemaNodeType.String,
        Pattern = @"^[^@]+@[^@]+$",
    };

    [Fact]
    public void Enum_value_not_in_list_reports_error()
    {
        var schema = CreateStatusSchema();

        var doc = JsonValue.Create("deleted");

        var errors = _validator.Validate(schema, doc);

        Assert.Single(errors);
        Assert.Contains("deleted", errors[0].Message);
    }

    [Fact]
    public void Valid_enum_value_passes()
    {
        var schema = CreateStatusSchema();

        var doc = JsonValue.Create("active");

        var errors = _validator.Validate(schema, doc);

        Assert.Empty(errors);
    }

    [Fact]
    public void String_below_minLength_reports_error()
    {
        var schema = new SchemaNode
        {
            Name = "code",
            Type = SchemaNodeType.String,
            MinLength = 3,
        };

        var doc = JsonValue.Create("ab");

        var errors = _validator.Validate(schema, doc);

        Assert.Single(errors);
        Assert.Contains("3", errors[0].Message);
    }

    [Fact]
    public void String_above_maxLength_reports_error()
    {
        var schema = new SchemaNode
        {
            Name = "code",
            Type = SchemaNodeType.String,
            MaxLength = 5,
        };

        var doc = JsonValue.Create("abcdef");

        var errors = _validator.Validate(schema, doc);

        Assert.Single(errors);
    }

    [Fact]
    public void String_matching_pattern_passes()
    {
        var schema = CreateEmailSchema();

        var doc = JsonValue.Create("test@example.com");

        var errors = _validator.Validate(schema, doc);

        Assert.Empty(errors);
    }

    [Fact]
    public void String_not_matching_pattern_reports_error()
    {
        var schema = CreateEmailSchema();

        var doc = JsonValue.Create("no-at-sign");

        var errors = _validator.Validate(schema, doc);

        Assert.Single(errors);
        Assert.Contains("Muster", errors[0].Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Const_mismatch_reports_error()
    {
        var schema = new SchemaNode
        {
            Name = "version",
            Type = SchemaNodeType.String,
            ConstValue = "1.0",
        };

        var doc = JsonValue.Create("2.0");

        var errors = _validator.Validate(schema, doc);

        Assert.Single(errors);
        Assert.Contains("1.0", errors[0].Message);
    }
}
