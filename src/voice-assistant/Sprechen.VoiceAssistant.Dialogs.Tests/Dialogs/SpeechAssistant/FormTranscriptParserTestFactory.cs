namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormTranscriptParserTestFactory
{
    public static IFormTranscriptParser Create()
        => new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver());
}
