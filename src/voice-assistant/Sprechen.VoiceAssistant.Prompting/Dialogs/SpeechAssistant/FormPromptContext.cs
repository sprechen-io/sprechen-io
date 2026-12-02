using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>Hält Sprache und Anrede für eine Modell- oder Vertragsansage zusammen.</summary>
public readonly struct FormPromptContext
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

    internal FormContract? GetContract()
    {
        if (_usesContract)
        {
            ArgumentNullException.ThrowIfNull(_contract, "contract");
        }

        return _contract;
    }
}
