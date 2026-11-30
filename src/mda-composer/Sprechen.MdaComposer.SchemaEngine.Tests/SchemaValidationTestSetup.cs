using System.Text.Json.Nodes;

namespace Sprechen.MdaComposer.SchemaEngine.Tests;

internal static class SchemaValidationTestSetup
{
    internal static SchemaNode Compile(string schemaName, string schemaJson)
    {
        return SchemaIntrospectorTestSetup.CreateIntrospector((schemaName, schemaJson))
            .Introspect(schemaName);
    }

    internal static IReadOnlyList<ValidationError> Validate(string schemaName, string schemaJson, string documentJson)
    {
        var schema = Compile(schemaName, schemaJson);
        var document = JsonNode.Parse(documentJson);

        return new SchemaValidator().Validate(schema, document);
    }
}
