using Moq;

namespace Sprechen.Voice.App.Tests.Pages;

internal static class LanguageTesterFixture
{
    public static Mock<ISupportedLanguagesClient> CreateGermanAndEnglishSupportedLanguagesClient(string defaultIsoCode)
    {
        return CreateSupportedLanguagesClient(
            defaultIsoCode,
            new SupportedLanguage("de", "Deutsch"),
            new SupportedLanguage("en", "English"));
    }

    public static Mock<ISupportedLanguagesClient> CreateSupportedLanguagesClient(
        string defaultIsoCode,
        params SupportedLanguage[] languages)
    {
        var client = new Mock<ISupportedLanguagesClient>(MockBehavior.Strict);
        client
            .Setup(service => service.GetAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SupportedLanguages(defaultIsoCode, languages));
        return client;
    }

    public static Mock<ISupportedLanguagesClient> CreateFailingSupportedLanguagesClient(Exception exception)
    {
        var client = new Mock<ISupportedLanguagesClient>(MockBehavior.Strict);
        client
            .Setup(service => service.GetAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(exception);
        return client;
    }
}
