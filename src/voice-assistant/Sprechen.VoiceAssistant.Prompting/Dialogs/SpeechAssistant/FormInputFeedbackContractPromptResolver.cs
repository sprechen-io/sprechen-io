using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>
/// Löst Rückmeldungen zur Formulareingabe aus dem Vertrag auf und verwendet
/// die eingebauten Standardtexte, wenn der Vertrag keine passende Vorlage liefert.
/// </summary>
internal sealed class FormInputFeedbackContractPromptResolver
{
    private readonly FormInputFeedbackFallbackPromptResolver fallbackPromptResolver = new();

    public string Resolve(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel,
        FormInputFeedbackCue cue)
    {
        ArgumentNullException.ThrowIfNull(contract);

        var fallback = fallbackPromptResolver.Resolve(isoCode, cue, politenessLevel);
        return ResolveContractCue(contract, isoCode, politenessLevel, cue, fallback);
    }

    public string ResolveAmbiguousInput(
        FormContract contract,
        string isoCode,
        string transcript,
        string? commandLabel,
        PolitenessLevel politenessLevel)
    {
        ArgumentNullException.ThrowIfNull(contract);

        // Die Standardvorlage erhält bereinigte Werte. Vertragsvorlagen erhalten die Originalwerte.
        var fallback = fallbackPromptResolver.ResolveAmbiguousInput(isoCode, transcript, commandLabel);
        var cue = FormInputFeedbackCue.ForAmbiguousInput(transcript, commandLabel);
        return ResolveContractCue(contract, isoCode, politenessLevel, cue, fallback);
    }

    public string? ResolveSilentInputFallbackLabel(
        FormContract contract,
        string isoCode,
        string silentInputFallback,
        PolitenessLevel politenessLevel)
    {
        ArgumentNullException.ThrowIfNull(contract);

        return FormInputFeedbackCue.ForSilentInputFallbackLabel(silentInputFallback) is { } cue
            ? Resolve(contract, isoCode, politenessLevel, cue)
            : null;
    }

    private static string ResolveContractCue(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel,
        FormInputFeedbackCue cue,
        string fallback)
        => cue.TemplateParameters is { } templateParameters
            ? FormPromptResolution.ResolvePromptOrFallback(
                contract, cue.PromptId, isoCode, politenessLevel, fallback, templateParameters)
            : FormPromptResolution.ResolvePromptOrFallback(
                contract, cue.PromptId, isoCode, politenessLevel, fallback);
}
