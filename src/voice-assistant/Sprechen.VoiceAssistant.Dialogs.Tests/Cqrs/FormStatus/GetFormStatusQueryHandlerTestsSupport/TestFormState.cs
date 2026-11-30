using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormStatus;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.FormStatus.GetFormStatusQueryHandlerTestsSupport;

internal sealed class TestFormState : IReadableFormStatus
{
    public TestFormState(
        string? currentFieldId,
        string? currentFieldGroupId,
        FormStatusCounts counts,
        int currentFieldIndex = 0,
        int currentFieldGroupIndex = 0)
    {
        CurrentFieldId = currentFieldId;
        CurrentFieldGroupId = currentFieldGroupId;
        TotalFields = counts.TotalFields;
        TotalFieldGroups = counts.TotalFieldGroups;
        OpenRequiredCount = counts.OpenRequiredCount;
        ValidationErrorCount = counts.ValidationErrorCount;
        CurrentFieldIndex = currentFieldIndex;
        CurrentFieldGroupIndex = currentFieldGroupIndex;
    }

    public string? CurrentFieldId { get; }

    public string? CurrentFieldGroupId { get; }

    public int TotalFields { get; }

    public int TotalFieldGroups { get; }

    public int OpenRequiredCount { get; }

    public int ValidationErrorCount { get; }

    public int CurrentFieldIndex { get; }

    public int CurrentFieldGroupIndex { get; }
}

internal readonly record struct FormStatusCounts(
    int TotalFields,
    int TotalFieldGroups,
    int OpenRequiredCount,
    int ValidationErrorCount);

