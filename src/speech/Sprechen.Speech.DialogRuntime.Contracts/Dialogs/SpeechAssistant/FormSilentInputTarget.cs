namespace Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

internal readonly record struct FormSilentInputTarget
{
    internal FormSilentInputTarget(string languageCode, string applicationId, string formId, string fieldId)
    {
        LanguageCode = languageCode.Trim();
        ApplicationId = applicationId.Trim();
        FormId = formId.Trim();
        FieldId = fieldId.Trim();
    }

    internal string LanguageCode { get; }

    internal string ApplicationId { get; }

    internal string FormId { get; }

    internal string FieldId { get; }

    internal static void ValidateIdentity(string languageCode, string applicationId, string formId, string fieldId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(formId);
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldId);
    }
}
