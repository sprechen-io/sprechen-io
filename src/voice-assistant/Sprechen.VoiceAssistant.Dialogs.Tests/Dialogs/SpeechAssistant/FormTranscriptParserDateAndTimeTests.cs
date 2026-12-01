namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormTranscriptParserTestCollection.Name)]
public sealed class FormTranscriptParserDateAndTimeTests
{
    private readonly IFormTranscriptParser _parser = FormTranscriptParserTestFactory.Create();

    [Fact]
    public void TryParseDate_IsoFormat_ReturnsIsoDate()
    {
        var outcome = _parser.ParseDate("de", "2025-01-02");

        Assert.True(outcome.Success);
        Assert.Equal("2025-01-02", outcome.CanonicalValue);
    }

    [Fact]
    public void TryParseTime_IsoFormat_ReturnsIsoTime()
    {
        var outcome = _parser.ParseTime("de", "14:05");

        Assert.True(outcome.Success);
        Assert.Equal("14:05", outcome.CanonicalValue);
    }
}
