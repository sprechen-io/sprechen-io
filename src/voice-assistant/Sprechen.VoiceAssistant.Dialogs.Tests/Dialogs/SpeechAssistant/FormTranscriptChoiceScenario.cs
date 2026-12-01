using System.Collections.Immutable;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormTranscriptChoiceScenario
{
    private readonly IFormTranscriptParser _parser = FormTranscriptParserTestFactory.Create();

    internal static ImmutableArray<FormChoiceOption> AlphaAndBeta { get; } = CreateOptions(
        ("A", "Alpha"),
        ("B", "Beta"));

    internal static ImmutableArray<FormChoiceOption> EmailAndSms { get; } = CreateOptions(
        ("email", "E-Mail"),
        ("sms", "SMS"));

    internal static ImmutableArray<FormChoiceOption> EmailPhoneAndSms { get; } = CreateOptions(
        ("email", "E-Mail"),
        ("phone", "Telefon"),
        ("sms", "SMS"));

    internal static ImmutableArray<FormChoiceOption> BerlinAndHamburg { get; } = CreateOptions(
        ("BER", "Berlin"),
        ("HAM", "Hamburg"));

    internal static ImmutableArray<FormChoiceOption> CreateOptions(params (string Code, string Label)[] choices)
        => ImmutableArray.CreateRange(choices.Select(static choice => new FormChoiceOption(choice.Code, choice.Label)));

    internal FormTranscriptParseOutcome ParseChoice(
        string isoCode,
        string transcript,
        ImmutableArray<FormChoiceOption> options,
        bool allowMultiple)
        => _parser.ParseChoice(isoCode, transcript, options, allowMultiple);

    internal void AssertSelection(
        string isoCode,
        string transcript,
        ImmutableArray<FormChoiceOption> options,
        bool allowMultiple,
        string expectedValue)
    {
        var outcome = ParseChoice(isoCode, transcript, options, allowMultiple);

        Assert.True(outcome.Success);
        Assert.Equal(expectedValue, outcome.CanonicalValue);
    }
}
