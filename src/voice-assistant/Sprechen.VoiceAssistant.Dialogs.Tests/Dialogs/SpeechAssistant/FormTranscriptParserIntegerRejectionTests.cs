namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormTranscriptParserTestCollection.Name)]
public sealed class FormTranscriptParserIntegerRejectionTests
{
    private readonly IFormTranscriptParser _parser = FormTranscriptParserTestFactory.Create();

    [Theory]
    [InlineData("nine eight seven")]
    [InlineData("neun acht sieben")]
    public void TryParseInteger_WithMultipleSpokenDigitWords_ReturnsFalse(string input)
    {
        Assert.False(_parser.ParseInteger("de", input).Success);
    }

    [Theory]
    [InlineData("three five", FormTranscriptParseFailureCategory.MultipleNumbers)]
    [InlineData("twenty thirty", FormTranscriptParseFailureCategory.MultipleNumbers)]
    [InlineData("5 twenty", FormTranscriptParseFailureCategory.MultipleNumbers)]
    [InlineData("ten thousand", FormTranscriptParseFailureCategory.NumberOutOfRange)]
    [InlineData("two million", FormTranscriptParseFailureCategory.NumberOutOfRange)]
    [InlineData("3.5", FormTranscriptParseFailureCategory.DecimalNotSupported)]
    public void TryParseInteger_EnglishAmbiguousOrUnsupported_RejectsWithReason(
        string input,
        FormTranscriptParseFailureCategory expected)
    {
        var outcome = _parser.ParseInteger("en", input);

        Assert.False(outcome.Success);
        Assert.NotNull(outcome.Failure);
        Assert.Equal(expected, outcome.Failure!.Category);
    }

    [Theory]
    [InlineData("3,5", FormTranscriptParseFailureCategory.DecimalNotSupported)]
    [InlineData("3.5", FormTranscriptParseFailureCategory.DecimalNotSupported)]
    [InlineData("3 5", FormTranscriptParseFailureCategory.MultipleNumbers)]
    [InlineData("zehntausend", FormTranscriptParseFailureCategory.NumberOutOfRange)]
    public void TryParseInteger_AmbiguousOrUnsupported_RejectsWithReason(
        string input,
        FormTranscriptParseFailureCategory expected)
    {
        var outcome = _parser.ParseInteger("de", input);

        Assert.False(outcome.Success);
        Assert.Null(outcome.CanonicalValue);
        Assert.NotNull(outcome.Failure);
        Assert.Equal(expected, outcome.Failure!.Category);
    }

    [Theory]
    [InlineData("zwei millionen")]
    [InlineData("drei Millionen")]
    [InlineData("2 Millionen")]
    [InlineData("fünf milliarden")]
    [InlineData("zwei dutzend")]
    [InlineData("1.000 millionen")]
    [InlineData("hundert millionen")]
    public void TryParseInteger_UnsupportedMagnitude_RejectsAsOutOfRange(string input)
    {
        var outcome = _parser.ParseInteger("de", input);

        Assert.False(outcome.Success);
        Assert.Null(outcome.CanonicalValue);
        Assert.NotNull(outcome.Failure);
        Assert.Equal(FormTranscriptParseFailureCategory.NumberOutOfRange, outcome.Failure!.Category);
    }

    [Theory]
    [InlineData("42 dreiundzwanzig")]
    [InlineData("3 und vier")]
    public void TryParseInteger_DigitPlusNumberWord_RejectsAsMultipleNumbers(string input)
    {
        var outcome = _parser.ParseInteger("de", input);

        Assert.False(outcome.Success);
        Assert.Null(outcome.CanonicalValue);
        Assert.NotNull(outcome.Failure);
        Assert.Equal(FormTranscriptParseFailureCategory.MultipleNumbers, outcome.Failure!.Category);
    }

    [Theory]
    [InlineData("3 5", FormTranscriptParseFailureCategory.MultipleNumbers)]
    [InlineData("zehntausend", FormTranscriptParseFailureCategory.NumberOutOfRange)]
    public void TryParseInteger_MultiNumberOrOversized_Rejects(
        string input,
        FormTranscriptParseFailureCategory expected)
    {
        var outcome = _parser.ParseInteger("de", input);

        Assert.False(outcome.Success);
        Assert.NotNull(outcome.Failure);
        Assert.Equal(expected, outcome.Failure!.Category);
    }

    [Fact]
    public void TryParseInteger_DecimalWithMagnitudeWord_IsRejected()
    {
        var outcome = _parser.ParseInteger("de", "1,5 Millionen");

        Assert.False(outcome.Success);
        Assert.NotNull(outcome.Failure);
        Assert.Contains(
            outcome.Failure!.Category,
            new[]
            {
                FormTranscriptParseFailureCategory.DecimalNotSupported,
                FormTranscriptParseFailureCategory.NumberOutOfRange,
            });
    }
}
