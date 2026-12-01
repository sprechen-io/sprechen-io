using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Xunit;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormChoiceQueryScenario;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormLocalizationResolverTestData;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormLocalizationResolverTests))]
public sealed class FormLocalizationResolverChoiceOptionTests
{
    [Fact]
    public void ResolveChoiceOptions_WhenVariableNotFound_ReturnsEmpty()
    {
        var resolver = CreateResolver("de");

        var result = resolver.ResolveChoiceOptions("nonExistentVar");

        Assert.Empty(result);
    }

    [Fact]
    public void ResolveChoiceOptions_WhenValueTypeIsNotObject_ReturnsEmpty()
    {
        var resolver = CreateChoiceResolver(JsonSerializer.SerializeToElement("string"));

        var result = resolver.ResolveChoiceOptions("testVar");

        Assert.Empty(result);
    }

    [Fact]
    public void ResolveChoiceOptions_WhenValuesIsMissing_ReturnsEmpty()
    {
        var resolver = CreateChoiceResolver(
            JsonSerializer.Deserialize<JsonElement>("""{ "kind": "enum" }"""));

        var result = resolver.ResolveChoiceOptions("testVar");

        Assert.Empty(result);
    }

    [Fact]
    public void ResolveChoiceOptions_WhenValuesIsNotArray_ReturnsEmpty()
    {
        var resolver = CreateChoiceResolver(
            JsonSerializer.Deserialize<JsonElement>("""{ "kind": "enum", "values": "not-an-array" }"""));

        var result = resolver.ResolveChoiceOptions("testVar");

        Assert.Empty(result);
    }

    [Fact]
    public void ResolveChoiceOptions_WhenCodeIsMissing_SkipsValue()
    {
        var option = JsonSerializer.SerializeToElement(new { displayName = new LocalizedText { ["de"] = "Test" } });
        var resolver = CreateChoiceResolver(EnumWithOptions(option));

        var result = resolver.ResolveChoiceOptions("testVar");

        Assert.Empty(result);
    }

    [Fact]
    public void ResolveChoiceOptions_WhenCodeIsEmpty_SkipsValue()
    {
        var resolver = CreateChoiceResolver(EnumWithOptions(Option("", new LocalizedText { ["de"] = "Test" })));

        var result = resolver.ResolveChoiceOptions("testVar");

        Assert.Empty(result);
    }

    [Fact]
    public void ResolveChoiceOptions_WhenValidCode_ReturnsOption()
    {
        var resolver = CreateChoiceResolver(
            EnumWithOptions(
                Option("opt1", new LocalizedText { ["de"] = "Option Eins", ["en"] = "Option One" }),
                Option("opt2", new LocalizedText { ["de"] = "Option Zwei", ["en"] = "Option Two" })));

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
        var resolver = CreateChoiceResolver(EnumWithOptions(Option("myCode")));

        var result = resolver.ResolveChoiceOptions("testVar");

        Assert.Single(result);
        Assert.Equal("myCode", result[0].Code);
        Assert.Equal("myCode", result[0].DisplayName);
    }

    [Fact]
    public void ResolveChoiceOptions_UsesRequestedLanguage()
    {
        var resolver = CreateChoiceResolver(
            EnumWithOptions(Option("opt1", new LocalizedText { ["de"] = "Deutsch", ["en"] = "English" })),
            language: "en");

        var result = resolver.ResolveChoiceOptions("testVar");

        Assert.Single(result);
        Assert.Equal("English", result[0].DisplayName);
    }

    [Fact]
    public void ResolveChoiceOptions_TrimsCode()
    {
        var resolver = CreateChoiceResolver(EnumWithOptions(Option("  spacedCode  ")));

        var result = resolver.ResolveChoiceOptions("testVar");

        Assert.Single(result);
        Assert.Equal("spacedCode", result[0].Code);
    }

    private static FormLocalizationResolver CreateChoiceResolver(JsonElement valueType, string language = "de")
    {
        var variable = new VariableDefinition
        {
            VariableId = VariableId.From("testVar"),
            ValueType = valueType
        };
        return CreateResolver(language, CreateVariables(("testVar", variable)));
    }
}
