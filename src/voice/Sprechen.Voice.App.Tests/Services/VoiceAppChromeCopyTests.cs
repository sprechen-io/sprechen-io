using Sprechen.Speech.App.Contracts.Dialogs.VoiceInterface;
using Sprechen.Voice.App.Services;

namespace Sprechen.Voice.App.Tests.Services;

[Collection(nameof(VoiceSettingsCopyTests))]
public sealed class VoiceAppChromeCopyTests
{
    [Fact]
    public void ChromeTexts_AreAvailableForAllSupportedLanguages()
    {
        var copy = new VoiceSettingsCopy();

        foreach (var isoCode in VoiceInterfaceModelCatalog.SupportedLanguages)
        {
            Assert.False(string.IsNullOrWhiteSpace(copy.Chrome.GetHomeTitle(isoCode)));
            Assert.False(string.IsNullOrWhiteSpace(copy.Chrome.GetDiagnosticModeNotice(isoCode)));
            Assert.False(string.IsNullOrWhiteSpace(copy.Chrome.GetInvalidStudyLinkHeading(isoCode)));
            Assert.False(string.IsNullOrWhiteSpace(copy.Chrome.GetInvalidStudyLinkMessage(isoCode)));
            Assert.False(string.IsNullOrWhiteSpace(copy.Chrome.GetLanguageTesterTitle(isoCode)));
            Assert.False(string.IsNullOrWhiteSpace(copy.Chrome.GetSettingsNavLabel(isoCode)));
            Assert.False(string.IsNullOrWhiteSpace(copy.Chrome.GetNavigationLabel(isoCode)));
            Assert.False(string.IsNullOrWhiteSpace(copy.Chrome.GetOpenNavigation(isoCode)));
            Assert.False(string.IsNullOrWhiteSpace(copy.Chrome.GetCloseNavigation(isoCode)));
            Assert.False(string.IsNullOrWhiteSpace(copy.Chrome.GetUnexpectedError(isoCode)));
            Assert.False(string.IsNullOrWhiteSpace(copy.Chrome.GetNotFoundHeading(isoCode)));
            Assert.False(string.IsNullOrWhiteSpace(copy.Chrome.GetNotFoundMessage(isoCode)));
        }
    }

    [Fact]
    public void NotFoundCopy_IsDisplayLanguageSpecificAndKeepsTheEnglishHostWording()
    {
        var copy = new VoiceSettingsCopy();

        Assert.Equal("Nicht gefunden", copy.Chrome.GetNotFoundHeading("de"));
        Assert.Equal("Not Found", copy.Chrome.GetNotFoundHeading("en"));
        Assert.Equal(
            "Entschuldigung, der gesuchte Inhalt existiert nicht.",
            copy.Chrome.GetNotFoundMessage("de"));
        Assert.Equal(
            "Sorry, the content you are looking for does not exist.",
            copy.Chrome.GetNotFoundMessage("en"));


        Assert.NotEqual(
            copy.Chrome.GetNotFoundHeading("de"),
            copy.Chrome.GetNotFoundHeading("en"));
        Assert.NotEqual(
            copy.Chrome.GetNotFoundMessage("de"),
            copy.Chrome.GetNotFoundMessage("en"));
        foreach (var isoCode in new[] { "fr", "es", "it" })
        {
            Assert.NotEqual(
                copy.Chrome.GetNotFoundHeading("en"),
                copy.Chrome.GetNotFoundHeading(isoCode));
            Assert.NotEqual(
                copy.Chrome.GetNotFoundMessage("en"),
                copy.Chrome.GetNotFoundMessage(isoCode));
        }
    }

    [Theory]
    [InlineData("de", "Ungültiger Studienlink", "Dieser Studienlink ist ungültig. Bitte prüfen Sie den Link oder wenden Sie sich an die Studienleitung.")]
    [InlineData("en", "Invalid study link", "This study link is invalid. Please check the link or contact the study coordinator.")]
    [InlineData("fr", "Lien d’étude non valide", "Ce lien d’étude n’est pas valide. Veuillez vérifier le lien ou contacter la personne responsable de l’étude.")]
    [InlineData("es", "Enlace del estudio no válido", "Este enlace del estudio no es válido. Compruebe el enlace o póngase en contacto con la persona responsable del estudio.")]
    [InlineData("it", "Link dello studio non valido", "Questo link dello studio non è valido. Controlli il link o contatti la persona responsabile dello studio.")]
    public void InvalidStudyLinkCopy_IsActionableInEverySupportedLanguage(
        string isoCode,
        string expectedHeading,
        string expectedMessage)
    {
        var copy = new VoiceSettingsCopy();

        Assert.Equal(expectedHeading, copy.Chrome.GetInvalidStudyLinkHeading(isoCode));
        Assert.Equal(expectedMessage, copy.Chrome.GetInvalidStudyLinkMessage(isoCode));
    }

    [Fact]
    public void DiagnosticModeNotice_IsDisplayLanguageSpecific()
    {
        var copy = new VoiceSettingsCopy();

        Assert.Equal("Diagnosebetrieb. Diese Sitzung wird aufgezeichnet.", copy.Chrome.GetDiagnosticModeNotice("de"));
        Assert.Equal("Diagnostic mode. This session is being recorded.", copy.Chrome.GetDiagnosticModeNotice("en"));
        Assert.NotEqual(copy.Chrome.GetDiagnosticModeNotice("de"), copy.Chrome.GetDiagnosticModeNotice("en"));
        foreach (var isoCode in new[] { "fr", "es", "it" })
        {
            Assert.NotEqual(copy.Chrome.GetDiagnosticModeNotice("en"), copy.Chrome.GetDiagnosticModeNotice(isoCode));
        }
    }

    [Fact]
    public void ChromeTexts_AreDisplayLanguageSpecificAndFallBackToTheModeledDefault()
    {
        var copy = new VoiceSettingsCopy();

        Assert.Equal("Sprachtester", copy.Chrome.GetLanguageTesterTitle("de"));
        Assert.Equal("Language Tester", copy.Chrome.GetLanguageTesterTitle("en"));
        Assert.NotEqual(copy.Chrome.GetOpenNavigation("de"), copy.Chrome.GetOpenNavigation("en"));


        Assert.Equal(copy.Chrome.GetHomeTitle("en"), copy.Chrome.GetHomeTitle("pt"));
        Assert.Equal(copy.Chrome.GetHomeTitle("en"), copy.Chrome.GetHomeTitle(null));
        Assert.Equal(
            copy.Chrome.GetInvalidStudyLinkHeading("en"),
            copy.Chrome.GetInvalidStudyLinkHeading("pt"));
        Assert.Equal(
            copy.Chrome.GetInvalidStudyLinkMessage("en"),
            copy.Chrome.GetInvalidStudyLinkMessage(null));
    }
}
