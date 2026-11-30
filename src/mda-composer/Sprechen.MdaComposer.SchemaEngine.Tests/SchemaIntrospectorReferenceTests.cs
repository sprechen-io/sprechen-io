using static Sprechen.MdaComposer.SchemaEngine.Tests.SchemaIntrospectorTestSetup;

namespace Sprechen.MdaComposer.SchemaEngine.Tests;

[Collection(nameof(SchemaIntrospectorTests))]
public sealed class SchemaIntrospectorReferenceTests
{
    [Fact]
    public void Introspect_InternalRef()
    {
        var schema = """
        {
            "type": "object",
            "properties": {
                "mode": { "$ref": "#/$defs/InputMode" }
            },
            "$defs": {
                "InputMode": {
                    "type": "string",
                    "enum": ["voice", "keyboard", "spelling"]
                }
            }
        }
        """;

        var introspector = CreateIntrospector(("test.schema.json", schema));

        var result = introspector.Introspect("test.schema.json");

        var modeProp = result.Properties![0];
        Assert.Equal(SchemaNodeType.String, modeProp.Type);
        Assert.NotNull(modeProp.EnumValues);
        Assert.Equal(3, modeProp.EnumValues.Count);
        Assert.Contains("voice", modeProp.EnumValues);
    }

    [Fact]
    public void Introspect_ExternalRef()
    {
        var shared = """
        {
            "$defs": {
                "LocalizedText": {
                    "type": "object",
                    "additionalProperties": { "type": "string" },
                    "minProperties": 1
                }
            }
        }
        """;

        var main = """
        {
            "type": "object",
            "properties": {
                "label": { "$ref": "shared.schema.json#/$defs/LocalizedText" }
            }
        }
        """;

        var introspector = CreateIntrospector(
            ("shared.schema.json", shared),
            ("main.schema.json", main));

        var result = introspector.Introspect("main.schema.json");

        var labelProp = result.Properties![0];
        Assert.Equal(SchemaNodeType.Object, labelProp.Type);
        Assert.True(labelProp.IsMap);
        Assert.Equal(1, labelProp.MinProperties);
    }

    [Fact]
    public void Introspect_ExternalRefAbsoluteUri()
    {
        var shared = """
        {
            "$defs": {
                "LanguageCode": {
                    "type": "string",
                    "pattern": "^[a-z]{2}$"
                }
            }
        }
        """;

        var main = """
        {
            "type": "object",
            "properties": {
                "lang": { "$ref": "https://example.com/schemas/shared.schema.json#/$defs/LanguageCode" }
            }
        }
        """;

        var introspector = CreateIntrospector(
            ("shared.schema.json", shared),
            ("main.schema.json", main));

        var result = introspector.Introspect("main.schema.json");

        var langProp = result.Properties![0];
        Assert.Equal(SchemaNodeType.String, langProp.Type);
        Assert.Equal("^[a-z]{2}$", langProp.Pattern);
    }

    [Fact]
    public void Introspect_Definitions()
    {
        var schema = """
        {
            "type": "object",
            "$defs": {
                "Status": {
                    "type": "string",
                    "enum": ["on", "off"]
                }
            }
        }
        """;

        var introspector = CreateIntrospector(("test.schema.json", schema));

        var result = introspector.Introspect("test.schema.json");

        Assert.NotNull(result.Definitions);
        Assert.Contains("Status", result.Definitions.Keys);
        Assert.Equal(2, result.Definitions["Status"].EnumValues!.Count);
    }

    [Fact]
    public void Introspect_CircularRef_DoesNotInfiniteLoop()
    {
        var schema = """
        {
            "type": "object",
            "properties": {
                "child": { "$ref": "#" }
            }
        }
        """;

        var introspector = CreateIntrospector(("test.schema.json", schema));

        var result = introspector.Introspect("test.schema.json");

        // Auf der ersten Ebene wird der zirkuläre Verweis noch zum Zieltyp aufgelöst.
        var childProp = result.Properties![0];
        Assert.Equal(SchemaNodeType.Object, childProp.Type);

        // Erst auf der zweiten Ebene wird der Zyklus erkannt.
        var nestedChild = childProp.Properties![0];
        Assert.Equal(SchemaNodeType.Unknown, nestedChild.Type);
        Assert.Contains("Circular", nestedChild.Description!);
    }
}
