using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Xunit;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormDialogTextResolverTests))]
public sealed class FormDialogTextResolverTests
{
    [Fact]
    public void ResolveSourceFormName_MatchingFormId_ReturnsLocalizedName()
    {
        var app = CreateApplicationWithForm("main-form", new LocalizedText { ["de"] = "Hauptformular", ["en"] = "Main Form" });

        var result = FormDialogTextResolver.ResolveSourceFormName(app, "main-form", "de");

        Assert.Equal("Hauptformular", result);
    }

    [Fact]
    public void ResolveSourceFormName_NoMatchingForm_ReturnsFormId()
    {
        var app = CreateApplicationWithForm("main-form", new LocalizedText { ["de"] = "Hauptformular" });

        var result = FormDialogTextResolver.ResolveSourceFormName(app, "other-form", "de");

        Assert.Equal("other-form", result);
    }

    [Fact]
    public void ResolveSourceFormName_NullApplication_ReturnsFormId()
    {
        var result = FormDialogTextResolver.ResolveSourceFormName(null!, "main-form", "de");

        Assert.Equal("main-form", result);
    }


    [Fact]
    public void ResolveCatalogText_ExactLanguageMatch_ReturnsLocalizedText()
    {
        var app = CreateApplicationWithForm("main", new LocalizedText { ["de"] = "Test" });
        var text = new LocalizedText { ["de"] = "Hallo", ["en"] = "Hello" };

        var result = FormDialogTextResolver.ResolveCatalogText(app, text, "de", "default");

        Assert.Equal("Hallo", result);
    }

    [Fact]
    public void ResolveCatalogText_FallbackToDefault_ReturnsDefaultLanguage()
    {
        var app = CreateApplication("test-app", defaultLanguage: "en");
        var text = new LocalizedText { ["en"] = "Hello" };

        var result = FormDialogTextResolver.ResolveCatalogText(app, text, "de", "default");

        Assert.Equal("Hello", result);
    }

    [Fact]
    public void ResolveCatalogText_NullText_ReturnsFallback()
    {
        var app = CreateApplication("test-app");

        var result = FormDialogTextResolver.ResolveCatalogText(app, null, "de", "fallback");

        Assert.Equal("fallback", result);
    }


    private static ApplicationDescriptor CreateApplication(string appId, string? defaultLanguage = null)
    {
        return new ApplicationDescriptor
        {
            ApplicationId = appId,
            DefaultLanguage = defaultLanguage ?? "en",
            SupportedLanguages = [defaultLanguage ?? "en", "de"],
            Forms = []
        };
    }

    private static ApplicationDescriptor CreateApplicationWithForm(string formId, LocalizedText displayName)
    {
        return new ApplicationDescriptor
        {
            ApplicationId = "test-app",
            DefaultLanguage = "en",
            SupportedLanguages = ["de", "en"],
            Forms = [new FormDescriptor { FormId = FormId.From(formId), DisplayName = displayName }]
        };
    }
}
