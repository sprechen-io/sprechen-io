using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>Hält Sprache und Anrede für eine Modell- oder Vertragsansage zusammen.</summary>
public readonly struct FormPromptContext : System.IEquatable<FormPromptContext>
{
    private readonly FormContract? _contract;
    private readonly bool _usesContract;

    public FormPromptContext(string isoCode, PolitenessLevel politenessLevel = PolitenessLevel.Formal)
    {
        IsoCode = isoCode;
        PolitenessLevel = politenessLevel;
    }

    public FormPromptContext(FormContract contract, string isoCode, PolitenessLevel politenessLevel)
        : this(isoCode, politenessLevel)
    {
        _contract = contract;
        _usesContract = true;
    }

    public string IsoCode { get; }

    public PolitenessLevel PolitenessLevel { get; }

    public bool Equals(FormPromptContext other)
        => _usesContract == other._usesContract
            && ReferenceEquals(_contract, other._contract)
            && IsoCode == other.IsoCode
            && PolitenessLevel == other.PolitenessLevel;

    public override bool Equals(object? obj)
        => obj is FormPromptContext other && Equals(other);

    public override int GetHashCode()
        => HashCode.Combine(_contract, _usesContract, IsoCode, PolitenessLevel);

    public static bool operator ==(FormPromptContext left, FormPromptContext right)
        => left.Equals(right);

    public static bool operator !=(FormPromptContext left, FormPromptContext right)
        => !left.Equals(right);

    internal FormContract? GetContract()
    {
        if (_usesContract)
        {
            ArgumentNullException.ThrowIfNull(_contract, "contract");
        }

        return _contract;
    }
}
