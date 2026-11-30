using static Sprechen.MdaComposer.SchemaEngine.Tests.SchemaIntrospectorTestSetup;

namespace Sprechen.MdaComposer.SchemaEngine.Tests;

[Collection(nameof(SchemaIntrospectorTests))]
public class SchemaIntrospectorTests
{
    [Fact]
    public void Introspect_PropertyWhoseSchemaForbidsIt_LeavesItOutInsteadOfThrowing()
    {
        // Ein boolesches Teilschema mit false verbietet die Eigenschaft. Die Inspektion
        // muss sie auslassen und die übrigen Eigenschaften weiterhin verarbeiten.
        var schema = """
        {
            "type": "object",
            "properties": {
                "kept": { "type": "string" },
                "forbidden": false
            }
        }
        """;

        var introspector = CreateIntrospector(("test.schema.json", schema));

        var result = introspector.Introspect("test.schema.json");

        Assert.NotNull(result.Properties);
        Assert.Equal(["kept"], result.Properties!.Select(property => property.Name));
    }

    [Fact]
    public void Introspect_SimpleStringProperty()
    {
        var schema = """
        {
            "type": "object",
            "properties": {
                "name": { "type": "string" }
            },
            "required": ["name"]
        }
        """;

        var introspector = CreateIntrospector(("test.schema.json", schema));

        var result = introspector.Introspect("test.schema.json");

        Assert.Equal(SchemaNodeType.Object, result.Type);
        Assert.NotNull(result.Properties);
        Assert.Single(result.Properties);

        var nameProp = result.Properties[0];
        Assert.Equal("name", nameProp.Name);
        Assert.Equal(SchemaNodeType.String, nameProp.Type);
        Assert.True(nameProp.IsRequired);
    }

    [Fact]
    public void Introspect_EnumProperty()
    {
        var schema = """
        {
            "type": "object",
            "properties": {
                "status": {
                    "type": "string",
                    "enum": ["active", "inactive", "pending"]
                }
            }
        }
        """;

        var introspector = CreateIntrospector(("test.schema.json", schema));

        var result = introspector.Introspect("test.schema.json");

        var statusProp = result.Properties![0];
        Assert.Equal(SchemaNodeType.String, statusProp.Type);
        Assert.NotNull(statusProp.EnumValues);
        Assert.Equal(3, statusProp.EnumValues.Count);
        Assert.Contains("active", statusProp.EnumValues);
        Assert.Contains("inactive", statusProp.EnumValues);
        Assert.Contains("pending", statusProp.EnumValues);
    }

    [Fact]
    public void Introspect_NumericConstraints()
    {
        var schema = """
        {
            "type": "object",
            "properties": {
                "confidence": {
                    "type": "integer",
                    "minimum": 0,
                    "maximum": 100,
                    "default": 85
                }
            }
        }
        """;

        var introspector = CreateIntrospector(("test.schema.json", schema));

        var result = introspector.Introspect("test.schema.json");

        var confProp = result.Properties![0];
        Assert.Equal(SchemaNodeType.Integer, confProp.Type);
        Assert.Equal(0, confProp.Minimum);
        Assert.Equal(100, confProp.Maximum);
        Assert.Equal(85, Convert.ToInt32(confProp.DefaultValue));
    }

    [Fact]
    public void Introspect_ArrayWithItems()
    {
        var schema = """
        {
            "type": "object",
            "properties": {
                "tags": {
                    "type": "array",
                    "items": { "type": "string" }
                }
            }
        }
        """;

        var introspector = CreateIntrospector(("test.schema.json", schema));

        var result = introspector.Introspect("test.schema.json");

        var tagsProp = result.Properties![0];
        Assert.Equal(SchemaNodeType.Array, tagsProp.Type);
        Assert.NotNull(tagsProp.Items);
        Assert.Equal(SchemaNodeType.String, tagsProp.Items.Type);
    }

    [Fact]
    public void Introspect_MapType()
    {
        var schema = """
        {
            "type": "object",
            "additionalProperties": { "type": "string" },
            "minProperties": 1
        }
        """;

        var introspector = CreateIntrospector(("test.schema.json", schema));

        var result = introspector.Introspect("test.schema.json");

        Assert.True(result.IsMap);
        Assert.NotNull(result.AdditionalProperties);
        Assert.Equal(SchemaNodeType.String, result.AdditionalProperties.Type);
    }

    [Fact]
    public void Introspect_NestedObject()
    {
        var schema = """
        {
            "type": "object",
            "properties": {
                "address": {
                    "type": "object",
                    "properties": {
                        "street": { "type": "string" },
                        "city": { "type": "string" }
                    },
                    "required": ["street"]
                }
            }
        }
        """;

        var introspector = CreateIntrospector(("test.schema.json", schema));

        var result = introspector.Introspect("test.schema.json");

        var addressProp = result.Properties![0];
        Assert.Equal(SchemaNodeType.Object, addressProp.Type);
        Assert.Equal(2, addressProp.Properties!.Count);

        var streetProp = addressProp.Properties.First(p => p.Name == "street");
        Assert.True(streetProp.IsRequired);

        var cityProp = addressProp.Properties.First(p => p.Name == "city");
        Assert.False(cityProp.IsRequired);
    }
}
