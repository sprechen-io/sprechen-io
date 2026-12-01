using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormRuleEngineTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormRuleEngineTestCollection.Name)]
public sealed class FormRuleEngineConstValueTests
{
    [Fact]
    public void TryParseConstValue_True_ReturnsBooleanTrue()
    {
        var json = ParseJson("true");

        var result = FormRuleEngine.TryParseConstValue(json, out var value);

        Assert.True(result);
        Assert.Equal(FormValueKind.Boolean, value.Kind);
        Assert.True(value.Boolean);
    }

    [Fact]
    public void TryParseConstValue_False_ReturnsBooleanFalse()
    {
        var json = ParseJson("false");

        var result = FormRuleEngine.TryParseConstValue(json, out var value);

        Assert.True(result);
        Assert.Equal(FormValueKind.Boolean, value.Kind);
        Assert.False(value.Boolean);
    }

    [Fact]
    public void TryParseConstValue_Integer_ReturnsInteger()
    {
        var json = ParseJson("123");

        var result = FormRuleEngine.TryParseConstValue(json, out var value);

        Assert.True(result);
        Assert.Equal(FormValueKind.Integer, value.Kind);
        Assert.Equal(123, value.Integer);
    }

    [Fact]
    public void TryParseConstValue_NegativeInteger_ReturnsInteger()
    {
        var json = ParseJson("-42");

        var result = FormRuleEngine.TryParseConstValue(json, out var value);

        Assert.True(result);
        Assert.Equal(FormValueKind.Integer, value.Kind);
        Assert.Equal(-42, value.Integer);
    }

    [Fact]
    public void TryParseConstValue_String_ReturnsString()
    {
        var json = ParseJson("\"hello world\"");

        var result = FormRuleEngine.TryParseConstValue(json, out var value);

        Assert.True(result);
        Assert.Equal(FormValueKind.String, value.Kind);
        Assert.Equal("hello world", value.String);
    }

    [Fact]
    public void TryParseConstValue_Null_ReturnsFalse()
    {
        var json = ParseJson("null");

        var result = FormRuleEngine.TryParseConstValue(json, out _);

        Assert.False(result);
    }

    [Fact]
    public void TryParseConstValue_Array_ReturnsFalse()
    {
        var json = ParseJson("[1, 2, 3]");

        var result = FormRuleEngine.TryParseConstValue(json, out _);

        Assert.False(result);
    }

    [Fact]
    public void TryParseConstValue_Object_ReturnsFalse()
    {
        var json = ParseJson("""{ "key": "value" }""");

        var result = FormRuleEngine.TryParseConstValue(json, out _);

        Assert.False(result);
    }
}
