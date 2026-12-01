using System.Text.Json;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

internal static class EvaluationTelemetryOutboxEnvelope
{
    internal static string ReadString(string body, string propertyName)
    {
        using var document = JsonDocument.Parse(body);
        return document.RootElement.GetProperty(propertyName).GetString()!;
    }

    internal static int ReadInt(string body, string propertyName)
    {
        using var document = JsonDocument.Parse(body);
        return document.RootElement.GetProperty(propertyName).GetInt32();
    }
}
