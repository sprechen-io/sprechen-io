namespace Sprechen.MdaComposer.SchemaEngine.Tests;

internal static class SchemaIntrospectorTestSetup
{
    internal static SchemaIntrospector CreateIntrospector(params (string name, string json)[] schemas)
    {
        var introspector = new SchemaIntrospector();
        foreach (var (name, json) in schemas)
        {
            introspector.RegisterSchema(name, json);
        }

        return introspector;
    }
}
