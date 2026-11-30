using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.CatalogPromptModelFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class SelectionConfirmationRenderingFixture
{
    public static TheoryData<string, PolitenessLevel, string, string> Locales =>
        new()
        {
            { "de", PolitenessLevel.Formal, "de@formal", "DE-FORMAL" },
            { "de", PolitenessLevel.Informal, "de@informal", "DE-INFORMAL" },
            { "en", PolitenessLevel.Formal, "en", "EN" },
            { "en", PolitenessLevel.Informal, "en", "EN" },
            { "fr", PolitenessLevel.Formal, "fr", "FR-FORMAL" },
            { "fr", PolitenessLevel.Informal, "fr@informal", "FR-INFORMAL" },
            { "es", PolitenessLevel.Formal, "es", "ES-FORMAL" },
            { "es", PolitenessLevel.Informal, "es@informal", "ES-INFORMAL" },
            { "it", PolitenessLevel.Formal, "it", "IT-FORMAL" },
            { "it", PolitenessLevel.Informal, "it@informal", "IT-INFORMAL" }
        };

    internal static CatalogPromptContext CreateGermanRegisterPromptContext(
        string promptId,
        string formalText,
        string informalText)
        => CreatePromptContext(CreatePrompt(promptId, ("de@formal", formalText), ("de@informal", informalText)));
}
