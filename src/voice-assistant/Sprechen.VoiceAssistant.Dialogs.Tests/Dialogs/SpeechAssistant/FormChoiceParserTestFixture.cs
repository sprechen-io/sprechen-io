using System.Collections.Immutable;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormValueParserTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormChoiceParserTestFixture
{
    internal static ImmutableArray<FormChoiceOption> CreateBinaryGenderOptions()
        => [new("m", "M\u00e4nnlich"), new("f", "Weiblich")];

    internal static ImmutableArray<FormChoiceOption> CreateAppleAndPearOptions(
        string apple = "Apfel",
        string pear = "Birne")
        => [new("a", apple), new("b", pear)];

    internal static ImmutableArray<FormChoiceOption> CreateApplePearAndCherryOptions()
        => CreateAppleAndPearOptions().Add(new("c", "Kirsche"));

    internal static ImmutableArray<FormChoiceOption> CreateColorOptions(
        string red,
        string green,
        string blue)
        => [new("red", red), new("green", green), new("blue", blue)];

    internal static void AssertSelectionValue(
        string requestedIsoCode,
        string valueTypeKind,
        string transcript,
        ImmutableArray<FormChoiceOption> options,
        string expectedValue)
    {
        var result = TryParseSelection(requestedIsoCode, valueTypeKind, transcript, options, out var value);

        Assert.True(result);
        Assert.Equal(expectedValue, value);
    }

    internal static void AssertSelectionRejected(
        string requestedIsoCode,
        string valueTypeKind,
        string transcript,
        ImmutableArray<FormChoiceOption> options)
    {
        var result = TryParseSelection(requestedIsoCode, valueTypeKind, transcript, options, out _);

        Assert.False(result);
    }

    private static bool TryParseSelection(
        string requestedIsoCode,
        string valueTypeKind,
        string transcript,
        ImmutableArray<FormChoiceOption> options,
        out string value)
    {
        var parser = CreateParser(requestedIsoCode);
        return parser.TryParseInput(false, valueTypeKind, transcript, options, out value);
    }
}
