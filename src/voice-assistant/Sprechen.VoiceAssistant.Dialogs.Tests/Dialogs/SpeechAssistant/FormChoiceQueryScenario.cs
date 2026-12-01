using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormChoiceQueryScenario
{
    internal static JsonElement EnumWithOptions(params JsonElement[] values)
        => JsonSerializer.SerializeToElement(new { kind = ValueTypeKinds.Enum, values });

    internal static JsonElement Option(string code, LocalizedText displayName)
        => JsonSerializer.SerializeToElement(new { code, displayName });

    internal static JsonElement Option(string code)
        => JsonSerializer.SerializeToElement(new { code });
}
