using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

/// <summary>
/// Bündelt Feldzuordnung und Ersetzungs- oder Leerungsabsicht für die stille Eingabe.
/// </summary>
public sealed class FormSilentInputRequest
{
    private FormSilentInputRequest(
        FormSilentInputTarget target,
        SpeechAssistantSilentInputControlKind controlKind,
        FormSilentInputIntentKind intentKind,
        string? value)
    {
        LanguageCode = target.LanguageCode;
        ApplicationId = target.ApplicationId;
        FormId = target.FormId;
        FieldId = target.FieldId;
        ControlKind = controlKind;
        IntentKind = intentKind;
        Value = value;
    }

    public string LanguageCode { get; }

    public string ApplicationId { get; }

    public string FormId { get; }

    public string FieldId { get; }

    public SpeechAssistantSilentInputControlKind ControlKind { get; }

    public FormSilentInputIntentKind IntentKind { get; }

    public string? Value { get; }

    public static FormSilentInputRequest Replace(
        string languageCode,
        string applicationId,
        string formId,
        string fieldId,
        SpeechAssistantSilentInputControlKind controlKind,
        string value)
    {
        FormSilentInputTarget.ValidateIdentity(languageCode, applicationId, formId, fieldId);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Replace requires a non-blank value.", nameof(value));
        }

        return new FormSilentInputRequest(
            new FormSilentInputTarget(languageCode, applicationId, formId, fieldId),
            controlKind,
            FormSilentInputIntentKind.Replace,
            value);
    }

    public static FormSilentInputRequest Clear(
        string languageCode,
        string applicationId,
        string formId,
        string fieldId,
        SpeechAssistantSilentInputControlKind controlKind)
    {
        FormSilentInputTarget.ValidateIdentity(languageCode, applicationId, formId, fieldId);
        return new FormSilentInputRequest(
            new FormSilentInputTarget(languageCode, applicationId, formId, fieldId),
            controlKind,
            FormSilentInputIntentKind.Clear,
            value: null);
    }
}
