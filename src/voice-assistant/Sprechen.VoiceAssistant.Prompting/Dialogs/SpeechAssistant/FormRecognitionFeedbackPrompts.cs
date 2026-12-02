using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>Formuliert Rückmeldungen zu nicht erkannter oder mehrdeutiger Eingabe.</summary>
public static class FormRecognitionFeedbackPrompts
{
    public static string GetUnrecognizedInputPrompt(FormPromptContext context)
        => FormInputFeedbackPromptResolver.Default.Resolve(context, new(FormDialogPromptIds.UnrecognizedInput));

    public static string GetUnrecognizedInputWithTranscriptPrompt(
        FormContract contract,
        string isoCode,
        string transcript,
        PolitenessLevel politenessLevel)
        => FormInputFeedbackPromptResolver.Default.Resolve(
            new FormPromptContext(contract, isoCode, politenessLevel),
            FormInputFeedbackCue.WithTranscript(FormDialogPromptIds.UnrecognizedInputWithTranscript, transcript));

    public static string GetUnrecognizedInputSecondPrompt(
        FormContract contract,
        string isoCode,
        string transcript,
        PolitenessLevel politenessLevel)
        => FormInputFeedbackPromptResolver.Default.Resolve(
            new FormPromptContext(contract, isoCode, politenessLevel),
            FormInputFeedbackCue.WithTranscript(FormDialogPromptIds.UnrecognizedInputSecond, transcript));

    public static string GetUnrecognizedInputThirdPrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel)
        => FormInputFeedbackPromptResolver.Default.Resolve(new FormPromptContext(contract, isoCode, politenessLevel), new(FormDialogPromptIds.UnrecognizedInputThird));

    public static string GetUnrecognizedInputThirdBeforeHelpPrompt(
        FormContract contract,
        string isoCode,
        PolitenessLevel politenessLevel)
        => FormInputFeedbackPromptResolver.Default.Resolve(new FormPromptContext(contract, isoCode, politenessLevel), new(FormDialogPromptIds.UnrecognizedInputThirdBeforeHelp));

    public static string GetAmbiguousInputVsCommandPrompt(
        FormPromptContext context,
        string transcript,
        string? commandLabel)
        => FormInputFeedbackPromptResolver.Default.ResolveAmbiguousInput(context, transcript, commandLabel);
}
