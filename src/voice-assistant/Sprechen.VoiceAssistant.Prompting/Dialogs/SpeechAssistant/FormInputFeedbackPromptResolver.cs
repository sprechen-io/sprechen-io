namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>Wählt Vertragsansagen oder eingebauten Standardtext für Eingaberückmeldungen.</summary>
internal sealed class FormInputFeedbackPromptResolver
{
    internal static FormInputFeedbackPromptResolver Default { get; } = new();

    private readonly FormInputFeedbackFallbackPromptResolver fallbackPromptResolver = new();

    internal string Resolve(FormPromptContext context, FormInputFeedbackCue cue)
    {
        var contract = context.GetContract();
        var fallback = fallbackPromptResolver.Resolve(context.IsoCode, cue, context.PolitenessLevel);

        return FormPromptResolution.ResolveOptionalContract(
            contract, context, cue.PromptId, fallback, cue.TemplateParameters);
    }

    internal string ResolveAmbiguousInput(FormPromptContext context, string transcript, string? commandLabel)
    {
        var contract = context.GetContract();
        // Die Standardvorlage erhält bereinigte Werte. Vertragsvorlagen erhalten die Originalwerte.
        var fallback = fallbackPromptResolver.ResolveAmbiguousInput(context.IsoCode, transcript, commandLabel);
        if (contract is null)
        {
            return fallback;
        }

        var cue = FormInputFeedbackCue.ForAmbiguousInput(transcript, commandLabel);
        return FormPromptResolution.ResolveOptionalContract(
            contract, context, cue.PromptId, fallback, cue.TemplateParameters);
    }

    internal string? ResolveSilentInputFallbackLabel(FormPromptContext context, string silentInputFallback)
    {
        context.GetContract();

        return FormInputFeedbackCue.ForSilentInputFallbackLabel(silentInputFallback) is { } cue
            ? Resolve(context, cue)
            : null;
    }
}
