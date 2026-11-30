using System.Text.Json;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Xunit;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormLocalizationResolverTestData;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormLocalizationResolverTests))]
public sealed class FormLocalizationResolverChoiceOptionTests
{
    [Fact]
    public void ResolveChoiceOptions_WhenVariableNotFound_ReturnsEmpty()
    {
        var variables = CreateVariables();
        var resolver = CreateResolver("de", variables);

        var result = resolver.ResolveChoiceOptions("nonExistentVar");

        Assert.Empty(result);
    }

    [Fact]
    public void ResolveChoiceOptions_WhenValueTypeIsNotObject_ReturnsEmpty()
    {
        var variables = CreateVariables(("testVar", CreateSimpleVariable()));
        var resolver = CreateResolver("de", variables);

        var result = resolver.ResolveChoiceOptions("testVar");

        Assert.Empty(result);
    }

    [Fact]
    public void ResolveChoiceOptions_WhenValuesIsMissing_ReturnsEmpty()
    {
        var valueType = JsonDocument.Parse("""{ "kind": "enum" }""").RootElement;
        var variables = CreateVariables(("testVar", CreateVariableWithValueType(valueType)));
        var resolver = CreateResolver("de", variables);

        var result = resolver.ResolveChoiceOptions("testVar");

        Assert.Empty(result);
    }

    [Fact]
    public void ResolveChoiceOptions_WhenValuesIsNotArray_ReturnsEmpty()
    {
        var valueType = JsonDocument.Parse("""{ "kind": "enum", "values": "not-an-array" }""").RootElement;
        var variables = CreateVariables(("testVar", CreateVariableWithValueType(valueType)));
        var resolver = CreateResolver("de", variables);

        var result = resolver.ResolveChoiceOptions("testVar");

        Assert.Empty(result);
    }

    [Fact]
    public void ResolveChoiceOptions_WhenCodeIsMissing_SkipsValue()
    {
        var valueType = JsonDocument.Parse("""
        {
            "kind": "enum",
            "values": [
                { "displayName": { "de": "Test" } }
            ]
        }
        """).RootElement;
        var variables = CreateVariables(("testVar", CreateVariableWithValueType(valueType)));
        var resolver = CreateResolver("de", variables);

        var result = resolver.ResolveChoiceOptions("testVar");

        Assert.Empty(result);
    }

    [Fact]
    public void ResolveChoiceOptions_WhenCodeIsEmpty_SkipsValue()
    {
        var valueType = JsonDocument.Parse("""
        {
            "kind": "enum",
            "values": [
                { "code": "", "displayName": { "de": "Test" } }
            ]
        }
        """).RootElement;
        var variables = CreateVariables(("testVar", CreateVariableWithValueType(valueType)));
        var resolver = CreateResolver("de", variables);

        var result = resolver.ResolveChoiceOptions("testVar");

        Assert.Empty(result);
    }

    [Fact]
    public void ResolveChoiceOptions_WhenValidCode_ReturnsOption()
    {
        var valueType = JsonDocument.Parse("""
        {
            "kind": "enum",
            "values": [
                { "code": "opt1", "displayName": { "de": "Option Eins", "en": "Option One" } },
                { "code": "opt2", "displayName": { "de": "Option Zwei", "en": "Option Two" } }
            ]
        }
        """).RootElement;
        var variables = CreateVariables(("testVar", CreateVariableWithValueType(valueType)));
        var resolver = CreateResolver("de", variables);

        var result = resolver.ResolveChoiceOptions("testVar");

        Assert.Equal(2, result.Length);
        Assert.Equal("opt1", result[0].Code);
        Assert.Equal("Option Eins", result[0].DisplayName);
        Assert.Equal("opt2", result[1].Code);
        Assert.Equal("Option Zwei", result[1].DisplayName);
    }

    [Fact]
    public void ResolveChoiceOptions_WhenNoDisplayName_UsesCode()
    {
        var valueType = JsonDocument.Parse("""
        {
            "kind": "enum",
            "values": [
                { "code": "myCode" }
            ]
        }
        """).RootElement;
        var variables = CreateVariables(("testVar", CreateVariableWithValueType(valueType)));
        var resolver = CreateResolver("de", variables);

        var result = resolver.ResolveChoiceOptions("testVar");

        Assert.Single(result);
        Assert.Equal("myCode", result[0].Code);
        Assert.Equal("myCode", result[0].DisplayName);
    }

    [Fact]
    public void ResolveChoiceOptions_UsesRequestedLanguage()
    {
        var valueType = JsonDocument.Parse("""
        {
            "kind": "enum",
            "values": [
                { "code": "opt1", "displayName": { "de": "Deutsch", "en": "English" } }
            ]
        }
        """).RootElement;
        var variables = CreateVariables(("testVar", CreateVariableWithValueType(valueType)));
        var resolver = CreateResolver("en", variables);

        var result = resolver.ResolveChoiceOptions("testVar");

        Assert.Single(result);
        Assert.Equal("English", result[0].DisplayName);
    }

    [Fact]
    public void ResolveChoiceOptions_TrimsCode()
    {
        var valueType = JsonDocument.Parse("""
        {
            "kind": "enum",
            "values": [
                { "code": "  spacedCode  " }
            ]
        }
        """).RootElement;
        var variables = CreateVariables(("testVar", CreateVariableWithValueType(valueType)));
        var resolver = CreateResolver("de", variables);

        var result = resolver.ResolveChoiceOptions("testVar");

        Assert.Single(result);
        Assert.Equal("spacedCode", result[0].Code);
    }


    private static VariableDefinition CreateSimpleVariable()
    {
        return new VariableDefinition
        {
            VariableId = VariableId.From("testVar"),
            ValueType = JsonDocument.Parse("\"string\"").RootElement
        };
    }

    private static VariableDefinition CreateVariableWithValueType(JsonElement valueType)
    {
        return new VariableDefinition
        {
            VariableId = VariableId.From("testVar"),
            ValueType = valueType
        };
    }
}
