using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormFieldTeachingSession
{
    private readonly EvaluationSession _session;

    internal FormFieldTeachingSession(FormContract contract, string sessionId = "test-session")
    {
        Contract = contract;
        _session = new EvaluationSession(sessionId, EvaluationChannel.Voice, "test-app", "form-1");
        StateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, _session);
    }

    internal FormContract Contract { get; }

    internal FormVoiceCommandStateTracker StateTracker { get; }

    internal Task<string> CaptureEntryPromptAsync(int fieldIndex, string isoCode = "de")
        => FormVoiceCommandFieldInteractionEntryPromptFixture.EnterFieldAndCaptureEntryPromptAsync(
            Contract, fieldIndex, _session, StateTracker, isoCode);

    internal async Task AssertStructuralReteachAsync(
        string fieldId,
        string isoCode,
        Func<FormContract, string, PolitenessLevel, string?> getStructuralHint)
    {
        var structuralHint = getStructuralHint(
            Contract,
            isoCode,
            new VoiceDialogSettings().GetPolitenessLevel());

        var (firstEntryPrompt, normalReEntryPrompt, failureReprompt, afterFailurePrompt) =
            await CaptureStructuralReteachPromptsAsync(fieldId, isoCode);

        Assert.False(string.IsNullOrWhiteSpace(structuralHint));
        Assert.Contains(structuralHint!, firstEntryPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain(structuralHint!, normalReEntryPrompt, StringComparison.Ordinal);
        Assert.Contains(structuralHint!, failureReprompt, StringComparison.Ordinal);
        Assert.DoesNotContain(structuralHint!, afterFailurePrompt, StringComparison.Ordinal);
    }

    internal async Task<(string FirstEntry, string ReEntry, string Failure, string AfterFailure)>
        CaptureStructuralReteachPromptsAsync(string fieldId, string isoCode)
    {
        var firstEntry = await CaptureEntryPromptAsync(fieldIndex: 0, isoCode);
        var reEntry = await CaptureEntryPromptAsync(fieldIndex: 0, isoCode);
        StateTracker.ArmStructuralTeachingReteach(fieldId);
        var failure = await CaptureEntryPromptAsync(fieldIndex: 0, isoCode);
        var afterFailure = await CaptureEntryPromptAsync(fieldIndex: 0, isoCode);
        return (firstEntry, reEntry, failure, afterFailure);
    }

    internal static async Task<(string First, string Second)> CaptureFirstEntryInTwoSessionsAsync(
        FormContract contract)
    {
        var firstSession = new FormFieldTeachingSession(contract, "session-1");
        var firstPrompt = await firstSession.CaptureEntryPromptAsync(fieldIndex: 0);

        var secondSession = new FormFieldTeachingSession(contract, "session-2");
        var secondPrompt = await secondSession.CaptureEntryPromptAsync(fieldIndex: 0);

        return (firstPrompt, secondPrompt);
    }
}
