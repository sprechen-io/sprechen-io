using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class AnchoredAccumulationParser
{
    private static readonly IReadOnlyDictionary<string, string> LetterMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Anton"] = "a",
        ["Berta"] = "b",
        ["Cesar"] = "c"
    };

    internal static Mock<IFormTranscriptParser> Create()
    {
        var parser = new Mock<IFormTranscriptParser>(MockBehavior.Loose);
        parser
            .Setup(p => p.ParseSpelling(It.IsAny<string>(), It.IsAny<string>()))
            .Returns<string, string>((_, transcript) =>
            {
                var letters = transcript.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Select(word => LetterMap.TryGetValue(word, out var letter) ? letter : null)
                    .ToArray();
                return letters.Length > 0 && letters.All(l => l is not null)
                    ? FormTranscriptParseOutcome.Succeeded(string.Concat(letters))
                    : FormTranscriptParseOutcome.Failed(FormTranscriptParseFailure.NotRecognized);
            });
        parser
            .Setup(p => p.ParseDigits(It.IsAny<string>(), It.IsAny<string>()))
            .Returns<string, string>((_, transcript) =>
            {
                var digits = transcript.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Select(word => word.ToLowerInvariant() switch { "eins" => "1", "zwei" => "2", "drei" => "3", _ => null })
                    .ToArray();
                return digits.Length > 0 && digits.All(d => d is not null)
                    ? FormTranscriptParseOutcome.Succeeded(string.Concat(digits))
                    : FormTranscriptParseOutcome.Failed(FormTranscriptParseFailure.NotRecognized);
            });
        parser
            .Setup(p => p.ParseChoice(It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<ImmutableArray<FormChoiceOption>>(), It.IsAny<bool>()))
            .Returns<string?, string, ImmutableArray<FormChoiceOption>, bool>((_, transcript, _, _) =>
                AnchoredAccumulationFields.ContactOptions.Any(option => string.Equals(option.Code, transcript.Trim(), StringComparison.OrdinalIgnoreCase))
                    ? FormTranscriptParseOutcome.Succeeded(transcript.Trim().ToLowerInvariant())
                    : FormTranscriptParseOutcome.Failed(FormTranscriptParseFailure.NotRecognized));

        return parser;
    }
}
