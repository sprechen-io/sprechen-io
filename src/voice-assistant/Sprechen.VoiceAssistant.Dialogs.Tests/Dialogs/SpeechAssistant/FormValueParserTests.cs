using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormValueParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormValueParserTests))]
public sealed class FormValueParserTests
{
    [Fact]
    public void Constructor_ThrowsOnNullIsoCode()
    {
        Assert.ThrowsAny<ArgumentException>(() => CreateParser(null!));
    }

    [Fact]
    public void Constructor_ThrowsOnEmptyIsoCode()
    {
        Assert.Throws<ArgumentException>(() => CreateParser(""));
    }

    [Fact]
    public void Constructor_ThrowsOnWhitespaceIsoCode()
    {
        Assert.Throws<ArgumentException>(() => CreateParser("   "));
    }
}
