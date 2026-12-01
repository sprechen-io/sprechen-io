using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.App.Contracts.Services;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.CatalogPromptModelFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class CatalogPromptComposerTests
{
    [Fact]
    public void ResolvePromptOrThrow_ResolvesSupportedLanguageInThatLanguage_NeverTheForeignFallback()
    {
        // Bei strikter Lokalisierung wird der deutsche Text auch für die formelle Anrede gewählt.
        // Die vorhandene englische Variante darf ihn nicht ersetzen.
        var promptContext = CreatePromptContext(
            CreatePrompt("app.help", ("de", "Deutscher Hilfetext"), ("en", "English help")));

        var prompt = CatalogPromptComposer.ResolvePromptOrThrow(
            promptContext,
            "app.help",
            "de",
            PolitenessLevel.Formal);

        Assert.Equal("Deutscher Hilfetext", prompt);
    }

    [Fact]
    public void ResolvePromptOrThrow_FailsClosedForUnresolvableSupportedLanguagePrompt()
    {
        // Fehlt der angeforderte Hinweis, wird ein Fehler für die fehlende lokalisierte Ressource ausgelöst.
        var promptContext = CreatePromptContext();

        var exception = Assert.Throws<ModeledVoiceResourcePromptException>(() =>
            CatalogPromptComposer.ResolvePromptOrThrow(
                promptContext,
                "missing.prompt",
                "de",
                PolitenessLevel.Formal));

        Assert.Equal(ModeledVoiceResourcePromptException.MissingLocalizedTextCodeValue, exception.Code);
    }

    [Fact]
    public void BuildNumberedSequencePrompt_ComposesIntroItemsAndTrailingPrompt()
    {
        var promptContext = CreatePromptContext(
            CreatePrompt(CatalogDialogPromptIds.FormListIntro, ("de", "INTRO {{count}}")),
            CreatePrompt(CatalogDialogPromptIds.FormListItem, ("de", "ITEM {{number}} {{name}}")),
            CreatePrompt(CatalogDialogPromptIds.FormListSelectPrompt, ("de", "TRAIL")));

        var forms = new[]
        {
            new FormInfo("a", "Alpha", []),
            new FormInfo("b", "Beta", [])
        };

        var prompt = CatalogPromptComposer.BuildNumberedSequencePrompt(
            new CatalogNumberedSequencePromptRequest<FormInfo>(
                promptContext,
                forms,
                "de",
                PolitenessLevel.Formal,
                new CatalogPromptSegment(
                    CatalogDialogPromptIds.FormListIntro,
                    new Dictionary<string, string?>
                    {
                        [CatalogPromptTemplateParameterNames.Count] = "2"
                    }),
                new CatalogPromptItemSegment<FormInfo>(
                    CatalogDialogPromptIds.FormListItem,
                    static (index, form) => new Dictionary<string, string?>
                    {
                        [CatalogPromptTemplateParameterNames.Number] = (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
                        [CatalogPromptTemplateParameterNames.Name] = form.DisplayName
                    }),
                new CatalogPromptSegment(
                    CatalogDialogPromptIds.FormListSelectPrompt)));

        Assert.Equal("INTRO 2 ITEM 1 Alpha ITEM 2 Beta TRAIL", prompt);
    }
}
