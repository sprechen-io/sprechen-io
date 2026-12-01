using Sprechen.MdaComposer.SchemaEngine;

namespace Sprechen.MdaComposer.SchemaEngine.Tests;

public sealed class SchemaConditionalValidationTests
{
    /// <summary>
    /// Beispiel mit einem Diskriminator und mehreren if/then-Bedingungen in allOf.
    /// Jede Bedingung muss erhalten bleiben, auch wenn dieselben Eigenschaften mehrfach vorkommen.
    /// </summary>
    private const string MultiConditionalSchema = """
        {
          "type": "object",
          "additionalProperties": false,
          "required": ["kind"],
          "properties": {
            "kind": { "type": "string", "enum": ["publicValue", "storedEntryPresence"] },
            "value": { "type": "string" }
          },
          "allOf": [
            {
              "if": { "properties": { "kind": { "const": "publicValue" } }, "required": ["kind"] },
              "then": { "properties": { "value": { "type": "string" } }, "required": ["value"] }
            },
            {
              "if": { "properties": { "kind": { "const": "storedEntryPresence" } }, "required": ["kind"] },
              "then": { "properties": { "value": { "not": {} } } }
            }
          ]
        }
        """;

    [Theory]
    [InlineData("""{ "kind": "publicValue", "value": "Jane Doe" }""", true)]
    [InlineData("""{ "kind": "publicValue" }""", false)]
    [InlineData("""{ "kind": "storedEntryPresence" }""", true)]
    [InlineData("""{ "kind": "storedEntryPresence", "value": "leak" }""", false)]
    public void EveryConditionalOfAnAllOfComposition_GatesIndependently(string json, bool expectValid)
    {
        var errors = SchemaValidationTestSetup.Validate(
            "multi.schema.json", MultiConditionalSchema, json)
            .Where(static error => error.Severity == ValidationSeverity.Error)
            .ToList();

        if (expectValid)
        {
            Assert.Empty(errors);
        }
        else
        {
            Assert.NotEmpty(errors);
        }
    }

    private const string PrivacyConditionalSchema = """
        {
          "type": "object",
          "properties": {
            "privacyClass": { "type": "string", "enum": ["public", "secret"] },
            "voiceInputPolicy": { "type": "string", "enum": ["allowed", "forbidden"] }
          },
          "required": ["privacyClass"],
          "if": {
            "properties": { "privacyClass": { "const": "secret" } },
            "required": ["privacyClass"]
          },
          "then": {
            "properties": { "voiceInputPolicy": { "const": "forbidden" } },
            "required": ["voiceInputPolicy"]
          },
          "else": {
            "properties": { "voiceInputPolicy": { "type": "string" } }
          }
        }
        """;

    [Fact]
    public void Conditional_IfMatches_ThenConstraintsApply()
    {
        var errors = SchemaValidationTestSetup.Validate(
            "privacy.schema.json", PrivacyConditionalSchema, """
            { "privacyClass": "secret", "voiceInputPolicy": "allowed" }
            """);

        Assert.NotEmpty(errors);
    }

    [Fact]
    public void Conditional_IfMatches_ThenConstraintsSatisfied_NoErrors()
    {
        var errors = SchemaValidationTestSetup.Validate(
            "privacy.schema.json", PrivacyConditionalSchema, """
            { "privacyClass": "secret", "voiceInputPolicy": "forbidden" }
            """);

        Assert.Empty(errors);
    }

    [Fact]
    public void Conditional_IfDoesNotMatch_ThenIgnored()
    {
        var errors = SchemaValidationTestSetup.Validate(
            "privacy.schema.json", PrivacyConditionalSchema, """
            { "privacyClass": "public", "voiceInputPolicy": "allowed" }
            """);

        Assert.Empty(errors);
    }

    [Fact]
    public void Conditional_IfDoesNotMatch_ElseApplies()
    {
        const string schemaWithElse = """
            {
              "type": "object",
              "properties": {
                "kind": { "type": "string" },
                "value": { "type": "string" }
              },
              "required": ["kind"],
              "if": {
                "properties": { "kind": { "const": "number" } },
                "required": ["kind"]
              },
              "then": {
                "properties": { "value": { "type": "string", "pattern": "^[0-9]+$" } }
              },
              "else": {
                "properties": { "value": { "type": "string", "pattern": "^[a-z]+$" } }
              }
            }
            """;
        var errors = SchemaValidationTestSetup.Validate(
            "kindvalue.schema.json", schemaWithElse, """
            { "kind": "text", "value": "123" }
            """);

        Assert.NotEmpty(errors);
    }

    [Fact]
    public void Conditional_InsideAllOf_WorksTransparently()
    {
        const string allOfWithConditional = """
            {
              "type": "object",
              "allOf": [
                {
                  "type": "object",
                  "properties": {
                    "privacyClass": { "type": "string" },
                    "voiceInputPolicy": { "type": "string" }
                  },
                  "if": {
                    "properties": { "privacyClass": { "const": "secret" } },
                    "required": ["privacyClass"]
                  },
                  "then": {
                    "properties": { "voiceInputPolicy": { "const": "forbidden" } },
                    "required": ["voiceInputPolicy"]
                  }
                }
              ]
            }
            """;
        var errors = SchemaValidationTestSetup.Validate(
            "allof-conditional.schema.json", allOfWithConditional, """
            { "privacyClass": "secret", "voiceInputPolicy": "allowed" }
            """);

        Assert.NotEmpty(errors);
    }

    [Fact]
    public void Conditional_NoIfKeyword_NoConditionalBranching()
    {
        const string noConditionalSchema = """
            {
              "type": "object",
              "properties": { "value": { "type": "string" } }
            }
            """;
        var schema = SchemaValidationTestSetup.Compile("plain.schema.json", noConditionalSchema);

        Assert.Null(schema.If);
        Assert.Null(schema.Then);
        Assert.Null(schema.Else);
    }
}
