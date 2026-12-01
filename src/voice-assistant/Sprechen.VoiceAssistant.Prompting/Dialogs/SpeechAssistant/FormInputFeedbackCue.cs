using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Speech.App.Contracts.PromptTemplates;

namespace Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;

/// <summary>
/// Verknüpft den modellierten Ansageschlüssel einer Eingaberückmeldung mit seinen Vorlagenparametern.
/// </summary>
internal readonly record struct FormInputFeedbackCue(
    string PromptId,
    IReadOnlyDictionary<string, string?>? TemplateParameters = null)
{
    private static readonly FormInputModeChangedPromptIdResolver InputModePromptIds = new();
    private static readonly FormSilentInputFallbackLabelPromptIdResolver SilentInputLabelPromptIds = new();

    public static FormInputFeedbackCue WithTranscript(string promptId, string transcript)
        => new(promptId, new Dictionary<string, string?>
        {
            [FormPromptTemplateParameterNames.Transcript] = transcript
        });

    public static FormInputFeedbackCue ForInputModeChange(InputMode inputMode, bool teachFullSpellingTail = true)
        => new(InputModePromptIds.Resolve(inputMode, teachFullSpellingTail));

    public static FormInputFeedbackCue WithSilentInputAlternative(
        string defaultPromptId,
        string alternativePromptId,
        string? silentInputFallback)
        => string.IsNullOrWhiteSpace(silentInputFallback)
            ? new(defaultPromptId)
            : new(alternativePromptId, new Dictionary<string, string?>
            {
                [FormPromptTemplateParameterNames.SilentInputFallback] = silentInputFallback
            });

    public static FormInputFeedbackCue ForReadbackOptIn(string fieldLabel)
        => new(FormDialogPromptIds.ReadbackOptIn, new Dictionary<string, string?>
        {
            [FormPromptTemplateParameterNames.FieldLabel] = fieldLabel
        });

    public static FormInputFeedbackCue ForAmbiguousInput(string transcript, string? commandLabel)
    {
        if (string.IsNullOrWhiteSpace(commandLabel))
        {
            return WithTranscript(FormDialogPromptIds.AmbiguousInputVsCommandWithoutLabel, transcript);
        }

        return new(FormDialogPromptIds.AmbiguousInputVsCommandWithLabel, new Dictionary<string, string?>
        {
            [FormPromptTemplateParameterNames.Transcript] = transcript,
            [FormPromptTemplateParameterNames.CommandLabel] = commandLabel
        });
    }

    public static FormInputFeedbackCue? ForSilentInputFallbackLabel(string silentInputFallback)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(silentInputFallback);

        var promptId = SilentInputLabelPromptIds.Resolve(silentInputFallback);
        return promptId is null ? null : new FormInputFeedbackCue(promptId);
    }
}
