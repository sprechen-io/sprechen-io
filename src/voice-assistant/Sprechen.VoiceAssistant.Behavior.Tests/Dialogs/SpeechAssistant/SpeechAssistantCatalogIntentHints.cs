using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.TestDoubles;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantCatalogIntentHints
{
    public static IReadOnlyList<CatalogVoiceIntent> CreateIntents()
    {
        var intents = FormsCatalogIntentTestCatalog.CreateIntents(FormsCatalogIntentTestCatalog.IntentVariant.SpeechAssistant);
        // Spreading an array preserves the array-backed read-only collection.
        return [.. intents.ToArray()];
    }

    public static IReadOnlyList<CatalogVoiceNumberWord> CreateNumberWords()
    {
        return [.. FormsCatalogIntentTestCatalog.CreateNumberWords()];
    }
}
