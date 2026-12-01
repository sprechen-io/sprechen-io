using Sprechen.Speech.State;

namespace Sprechen.Speech.State.Tests.DialogExamples;

internal static class ExampleFourDigitCode
{
    private const int RequiredCodeDigits = 4;

    private static readonly IReadOnlyDictionary<string, char> DigitWords = new Dictionary<string, char>(StringComparer.OrdinalIgnoreCase)
    {
        ["null"] = '0',
        ["eins"] = '1',
        ["ein"] = '1',
        ["zwei"] = '2',
        ["drei"] = '3',
        ["vier"] = '4',
        ["fünf"] = '5',
        ["fuenf"] = '5',
        ["sechs"] = '6',
        ["sieben"] = '7',
        ["acht"] = '8',
        ["neun"] = '9'
    };

    internal static StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext> CommitFourDigitCode(ExampleDialogState state, string input)
    {
        if (!TryParseFourDigitCode(input, out var code))
        {
            return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithEffects(
                state,
                new ExamplePromptEffect("Code nicht erkannt. Bitte erneut."));
        }

        var next = state
            .WithValue(ExampleFieldId.FourDigitCode, code)
            with
            {
                Phase = ExampleDialogPhase.AwaitingCodeConfirmation
            };

        return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithEffects(
            next,
            new ExamplePromptEffect($"{FormatCodeForPrompt(code)} -- weiter?"));
    }

    internal static StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext> DeleteLastBlock(ExampleDialogState state)
    {
        if (state.FocusField != ExampleFieldId.FourDigitCode)
        {
            return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithoutEffects(state);
        }

        var next = state.WithoutValue(ExampleFieldId.FourDigitCode) with
        {
            Phase = ExampleDialogPhase.AwaitingInput
        };

        return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithEffects(next, new ExamplePromptEffect("Block gelöscht."));
    }

    private static bool TryParseFourDigitCode(string input, out string code)
    {
        ArgumentNullException.ThrowIfNull(input);

        var buffer = new List<char>(RequiredCodeDigits);
        var tokens = input.Split([' ', '-', '–', '—', ',', '.', ';', ':'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        foreach (var token in tokens)
        {
            if (token.All(char.IsDigit))
            {
                foreach (var digit in token)
                {
                    buffer.Add(digit);
                    if (buffer.Count == RequiredCodeDigits)
                    {
                        code = new string([.. buffer]);
                        return true;
                    }
                }

                continue;
            }

            if (DigitWords.TryGetValue(token, out var mapped))
            {
                buffer.Add(mapped);
                if (buffer.Count == RequiredCodeDigits)
                {
                    code = new string([.. buffer]);
                    return true;
                }
            }
        }

        code = string.Empty;
        return false;
    }

    private static string FormatCodeForPrompt(string code)
    {
        ArgumentNullException.ThrowIfNull(code);

        var words = code.Select(ToGermanDigitWord).ToArray();
        if (words.Length > 0)
        {
            words[0] = Capitalize(words[0]);
        }

        return string.Join("--", words);
    }

    private static string ToGermanDigitWord(char digit)
    {
        return digit switch
        {
            '0' => "null",
            '1' => "eins",
            '2' => "zwei",
            '3' => "drei",
            '4' => "vier",
            '5' => "fünf",
            '6' => "sechs",
            '7' => "sieben",
            '8' => "acht",
            '9' => "neun",
            _ => digit.ToString()
        };
    }

    private static string Capitalize(string word)
    {
        if (string.IsNullOrWhiteSpace(word))
        {
            return word;
        }

        if (word.Length == 1)
        {
            return word.ToUpperInvariant();
        }

        return char.ToUpperInvariant(word[0]) + word[1..];
    }
}
