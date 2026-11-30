namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormSelectionPromptBuilderCandidates
{
    internal static SelectionCandidate<FormInfo> CreateCandidate(
        string identifier,
        string displayName,
        int stableNumber)
    {
        var form = new FormInfo(identifier, displayName, []);
        return SelectionCandidate<FormInfo>.Create(
            form,
            identifier,
            displayName,
            stableNumber,
            SelectionRevision.Initial);
    }
}
