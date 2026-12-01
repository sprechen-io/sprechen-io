using System.Reflection;
using Xunit;

namespace Sprechen.Web.HostSupport.Tests.Endpoints;

internal static class DiagnosticsFieldCoverage
{
    internal const string EventField = "event";
    internal const string TimestampField = "ts";

    public static IReadOnlyList<string> DiagnosticModeFields { get; } =
    [
        "sessionId",
        "clientCorrelationId",
        "operatingMode",
    ];

    public static string[] GetLoggableFields(Type endpoint)
    {
        var field = endpoint.GetField("LoggableFields", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(field);
        return Assert.IsType<string[]>(field!.GetValue(null));
    }

    public static void AssertAllSentFieldsAreLoggable(
        Type endpoint,
        string[] sentFields,
        string missingFieldsMessage,
        string messageSuffix = "")
    {
        AssertNoMissingFields(sentFields, GetLoggableFields(endpoint), missingFieldsMessage, messageSuffix);
    }

    public static void AssertAllLoggableFieldsAreSent(Type endpoint, string[] sentFields, string orphanedFieldsMessage)
    {
        AssertNoMissingFields(GetLoggableFields(endpoint), sentFields, orphanedFieldsMessage, "");
    }

    public static void AssertDiagnosticModeFieldsAreLoggable(Type endpoint)
    {
        var allowed = GetLoggableFields(endpoint);
        foreach (var field in DiagnosticModeFields)
        {
            Assert.Contains(field, allowed);
        }
    }

    private static void AssertNoMissingFields(
        string[] expected,
        string[] actual,
        string message,
        string messageSuffix)
    {
        var missing = expected.Where(name => !actual.Contains(name)).ToList();
        Assert.True(missing.Count == 0, message + string.Join(", ", missing) + messageSuffix);
    }
}
