using System.Collections.Immutable;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormValueParserTestFixture
{
    internal static FormValueParser CreateParser(string requestedIsoCode)
        => new(requestedIsoCode, new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver()));

    internal static FormValueParser CreateParser(string requestedIsoCode, string diacriticsStrategy)
        => new(requestedIsoCode, new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver()), diacriticsStrategy);

    internal static ImmutableArray<FormChoiceOption> CreateAppleAndPearOptions()
        => [new("a", "Apfel"), new("b", "Birne")];

    internal static ImmutableArray<FormChoiceOption> CreateApplePearAndCherryOptions()
        => CreateAppleAndPearOptions().Add(new("c", "Kirsche"));

    internal static bool TryParseSelection(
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
