using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormTranscriptLexiconTestFixture
{
    internal static readonly string LexiconJson = ReadEmbeddedLexicon();

    internal static FormTranscriptLexicon DeserializeStrictly()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        };

        return JsonSerializer.Deserialize<FormTranscriptLexicon>(LexiconJson, options)
            ?? throw new InvalidOperationException("The embedded transcript lexicon could not be deserialized.");
    }

    private static string ReadEmbeddedLexicon()
    {
        var assembly = typeof(EmbeddedFormTranscriptLexiconProvider).Assembly;
        using var stream = assembly.GetManifestResourceStream(FormTranscriptLexiconResourceNames.Default)
            ?? throw new InvalidOperationException("The embedded transcript lexicon resource is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
