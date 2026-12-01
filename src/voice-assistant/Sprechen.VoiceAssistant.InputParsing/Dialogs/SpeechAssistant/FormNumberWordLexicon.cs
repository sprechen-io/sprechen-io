namespace Sprechen.VoiceAssistant.InputParsing.Dialogs.SpeechAssistant;

/// <summary>
/// Ordnet gesprochene Zahlwörter den Einern, Zahlen von 10 bis 19, Zehnern und Größenordnungen zu.
/// Die Regeln für zusammengesetzte Zahlen liegen in den Sprachparsern.
/// </summary>
internal sealed class FormNumberWordLexicon
{
    public Dictionary<string, int> Units { get; init; } = new(StringComparer.Ordinal);

    public Dictionary<string, int> Teens { get; init; } = new(StringComparer.Ordinal);

    public Dictionary<string, int> Tens { get; init; } = new(StringComparer.Ordinal);

    public Dictionary<string, long> Scales { get; init; } = new(StringComparer.Ordinal);

    internal Dictionary<string, int> CreateAtomIndex(bool includeTens)
    {
        var atoms = new Dictionary<string, int>(StringComparer.Ordinal);
        AddAtoms(atoms, Units);
        AddAtoms(atoms, Teens);
        if (includeTens)
        {
            AddAtoms(atoms, Tens);
        }

        return atoms;
    }

    internal string? FindScaleWord(long multiplier)
    {
        foreach (var (word, value) in Scales)
        {
            if (value == multiplier)
            {
                return word;
            }
        }

        return null;
    }

    private static void AddAtoms(Dictionary<string, int> atoms, Dictionary<string, int> words)
    {
        foreach (var (word, value) in words)
        {
            atoms[word] = value;
        }
    }
}
