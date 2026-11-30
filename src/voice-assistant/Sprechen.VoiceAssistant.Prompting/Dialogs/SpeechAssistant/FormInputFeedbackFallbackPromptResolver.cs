using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.App.Contracts.PromptTemplates;

namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>
/// Liefert die eingebauten Standardansagen für Rückmeldungen zur Formulareingabe,
/// wenn der Vertrag keine eigene Vorlage bereitstellt.
/// </summary>
internal sealed class FormInputFeedbackFallbackPromptResolver
{
    public string Resolve(
        string isoCode,
        FormInputFeedbackCue cue,
        PolitenessLevel politenessLevel = PolitenessLevel.Formal)
    {
        var promptId = cue.PromptId is FormDialogPromptIds.ReadbackOptIn
            or FormDialogPromptIds.InputModeUnavailable
            or FormDialogPromptIds.CommandParkWaiting
                ? FormDialogPromptIdVariantResolver.ResolvePolitenessVariantPromptId(cue.PromptId, politenessLevel)
                : cue.PromptId;

        return cue.TemplateParameters is { } templateParameters
            ? FormPromptResolution.ResolveFallbackPrompt(isoCode, promptId, templateParameters)
            : FormPromptResolution.ResolveFallbackPrompt(isoCode, promptId);
    }

    public string ResolveAmbiguousInput(string isoCode, string transcript, string? commandLabel)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(transcript);

        return Resolve(
            isoCode,
            FormInputFeedbackCue.ForAmbiguousInput(transcript.Trim(), commandLabel?.Trim()));
    }

    public string? ResolveSilentInputFallbackLabel(string isoCode, string silentInputFallback)
        => FormInputFeedbackCue.ForSilentInputFallbackLabel(silentInputFallback) is { } cue
            ? Resolve(isoCode, cue)
            : null;
}
