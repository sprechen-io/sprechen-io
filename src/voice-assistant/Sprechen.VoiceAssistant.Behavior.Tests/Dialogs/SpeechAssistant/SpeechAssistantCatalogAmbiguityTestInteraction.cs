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
}
