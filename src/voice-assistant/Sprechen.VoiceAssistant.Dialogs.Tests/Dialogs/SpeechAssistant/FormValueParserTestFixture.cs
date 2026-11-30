namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormValueParserTestFixture
{
    internal static FormValueParser CreateParser(string requestedIsoCode)
        => new(requestedIsoCode, new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver()));

    internal static FormValueParser CreateParser(string requestedIsoCode, string diacriticsStrategy)
        => new(requestedIsoCode, new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver()), diacriticsStrategy);
}
