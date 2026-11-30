using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

internal static class SpeechAssistantCatalogAmbiguityTestInteraction
{
    internal static readonly TimeSpan EndToEndTimeout = TimeSpan.FromSeconds(10);
    internal static readonly TimeSpan SimulatedUserResponseDelay = TimeSpan.FromMilliseconds(25);

    internal static UserLanguageState CreateGermanUserLanguageState()
    {
        var state = new UserLanguageState();
        state.SetSelectedIsoCode("de");
        state.SetSelectedPolitenessLevel(PolitenessLevel.Formal);
        return state;
    }

    internal static int FindIndex(IReadOnlyList<string> calls, string expected, int startIndex = 0)
    {
        for (var index = Math.Max(0, startIndex); index < calls.Count; index++)
        {
            if (string.Equals(calls[index], expected, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }

    internal static string DescribeCalls(IEnumerable<string> calls)
        => $"Spoken calls: {string.Join(" | ", calls)}";
}
