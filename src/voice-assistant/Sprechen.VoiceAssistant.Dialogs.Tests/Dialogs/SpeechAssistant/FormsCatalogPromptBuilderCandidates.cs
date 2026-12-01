namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormsCatalogPromptBuilderCandidates
{
    internal static SelectionCandidate<ApplicationInfo>[] CreateAlphaAndBetaCandidates()
        =>
        [
            CreateCandidate("alpha", "Alpha", 1),
            CreateCandidate("beta", "Beta", 2)
        ];

    internal static SelectionCandidate<ApplicationInfo> CreateCandidate(
        string identifier,
        string displayName,
        int stableNumber)
    {
        var application = new ApplicationInfo(identifier, displayName, "desc", []);
        return SelectionCandidate<ApplicationInfo>.Create(
            application,
            identifier,
            displayName,
            stableNumber,
            SelectionRevision.Initial);
    }
}
