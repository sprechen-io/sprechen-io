namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormValueParserTests))]
public sealed class FormValueParserStoredValueTests
{
    [Theory]
    [InlineData("true", true)]
    [InlineData("false", false)]
    [InlineData("True", true)]
    [InlineData("False", false)]
    public void TryParseFormValue_Boolean_ParsesCorrectly(string input, bool expected)
    {
        var result = FormValueParser.TryParseFormValue(input, ValueTypeKinds.Boolean, out var value);

        Assert.True(result);
        Assert.Equal(FormValueKind.Boolean, value.Kind);
        Assert.Equal(expected, value.Boolean);
    }

    [Theory]
    [InlineData("42", 42)]
    [InlineData("-1", -1)]
    [InlineData("0", 0)]
    public void TryParseFormValue_Integer_ParsesCorrectly(string input, int expected)
    {
        var result = FormValueParser.TryParseFormValue(input, ValueTypeKinds.Integer, out var value);

        Assert.True(result);
        Assert.Equal(FormValueKind.Integer, value.Kind);
        Assert.Equal(expected, value.Integer);
    }

    [Fact]
    public void TryParseFormValue_Set_ParsesPipeSeparated()
    {
        var result = FormValueParser.TryParseFormValue("a|b|c", ValueTypeKinds.Set, out var value);

        Assert.True(result);
        Assert.Equal(FormValueKind.Set, value.Kind);
        Assert.Equal(3, value.Set.Length);
        Assert.Equal("a", value.Set[0]);
        Assert.Equal("b", value.Set[1]);
        Assert.Equal("c", value.Set[2]);
    }

    [Fact]
    public void TryParseFormValue_String_ReturnsString()
    {
        var result = FormValueParser.TryParseFormValue("hello world", ValueTypeKinds.String, out var value);

        Assert.True(result);
        Assert.Equal(FormValueKind.String, value.Kind);
        Assert.Equal("hello world", value.String);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void TryParseFormValue_EmptyInput_ReturnsFalse(string input)
    {
        var result = FormValueParser.TryParseFormValue(input, ValueTypeKinds.String, out _);

        Assert.False(result);
    }

    [Fact]
    public void TryParseFormValue_InvalidBoolean_ReturnsFalse()
    {
        var result = FormValueParser.TryParseFormValue("maybe", ValueTypeKinds.Boolean, out _);

        Assert.False(result);
    }

    [Fact]
    public void TryParseFormValue_InvalidInteger_ReturnsFalse()
    {
        var result = FormValueParser.TryParseFormValue("not a number", ValueTypeKinds.Integer, out _);

        Assert.False(result);
    }
}
