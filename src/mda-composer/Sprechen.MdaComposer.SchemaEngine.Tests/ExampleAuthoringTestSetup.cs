namespace Sprechen.MdaComposer.SchemaEngine.Tests;

internal static class ExampleAuthoringTestSetup
{
    internal const string TestSchemaFileName = "test.schema.json";

    internal static ComposerRootSchemaInfo CreateTestRootInfo()
        => new(TestSchemaFileName, "Test Root", "Tests", "Test root schema");

    internal static SchemaNode CreateRootWithRequiredTitle(params SchemaNode[] additionalProperties)
        => new()
        {
            Name = "(root)",
            Type = SchemaNodeType.Object,
            Properties =
            [
                new SchemaNode
                {
                    Name = "title",
                    Type = SchemaNodeType.String,
                    IsRequired = true,
                },
                ..additionalProperties,
            ],
        };
}
