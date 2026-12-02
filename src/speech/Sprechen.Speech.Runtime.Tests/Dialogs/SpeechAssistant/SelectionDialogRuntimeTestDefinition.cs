namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SelectionDialogRuntimeTestDefinition
{
    internal static readonly SelectionDialogInteractionSettings DefaultInteractionSettings = new(1.0d, 0, false, 85, 65);

    internal static Task<string> ExecuteTwoCandidateDialogAsync(
        SelectionDialogSpeechTurnRunner speech,
        SelectionDialogOutcomeHandlers<string, string> outcomes,
        SelectionDialogPromptProviders<string>? prompts = null,
        SpeechAssistantTraceContext? trace = null)
    {
        var runtime = new SelectionDialogRuntime<string, string>(
            CreateDefinition(speech, ["eins", "zwei"], outcomes, prompts, trace: trace));
        return runtime.ExecuteAsync(CancellationToken.None);
    }

    internal static Task<string> ExecuteConfirmAndLaunchAsync(
        SelectionDialogRuntimeTestCapture capture,
        ITextToSpeechPlayer textToSpeechPlayer,
        SpeechAssistantTraceContext? trace = null)
        => ExecuteTwoCandidateDialogAsync(
            capture.CreateTurnRunner(textToSpeechPlayer),
            outcomes: CreateOutcomes(ConfirmRecognizedCandidateAsync, CreateLaunch()),
            trace: trace);

    internal static Task<string> ExecuteConfirmationWithCancellationReasonAsync(
        SelectionDialogRuntimeTestCapture capture,
        ITextToSpeechPlayer textToSpeechPlayer)
        => ExecuteTwoCandidateDialogAsync(
            capture.CreateTurnRunner(textToSpeechPlayer),
            outcomes: CreateOutcomes(
                onListeningInputAsync: ConfirmRecognizedCandidateAsync,
                createCancelledResult: ProjectCancellationReason));

    internal static SelectionDialogExecutionDefinition<string, string> CreateDefinition(
        SelectionDialogSpeechTurnRunner speech,
        IReadOnlyList<string> items,
        SelectionDialogOutcomeHandlers<string, string>? outcomes = null,
        SelectionDialogPromptProviders<string>? prompts = null,
        SpeechTranscript? initialListeningTranscript = null,
        SpeechAssistantTraceContext? trace = null,
        string isoCode = "de")
    {
        var candidateMatcher = CreateCandidateMatcher();
        return new SelectionDialogExecutionDefinition<string, string>(
            new SelectionDialogExecutionSettings<string>(
                speech,
                isoCode,
                candidateMatcher.CreateSnapshot(items, SelectionRevision.Initial),
                launchPolicy: new(
                    DefaultInteractionSettings,
                    MaxRetries: 2,
                    NoInputTimeoutMs: 500),
                runContext: new(
                    InitialListeningTranscript: initialListeningTranscript,
                    Trace: trace ?? CreateTrace(null, null))),
            prompts ?? SelectionDialogRuntimeTestPrompts.CreatePrompts(),
            outcomes ?? CreateOutcomes(),
            new SelectionConfirmationTransitionPolicy<string>(
                candidateMatcher,
                DefaultInteractionSettings.SttMinConfidenceToAccept,
                DefaultInteractionSettings.SttMinConfidenceToConfirm));
    }

    internal static SelectionDialogOutcomeHandlers<string, string> CreateOutcomes(
        Func<string, SelectionDialogTurnSnapshot<string>, SelectionDialogPrompt?, CancellationToken, Task<SelectionDialogIntentStep<string>>>? onListeningInputAsync = null,
        SelectionDialogLaunchDefinition<string, string>? selectedLaunch = null,
        Func<SelectionDialogCompletionReason, SelectionDialogTurnSnapshot<string>, string>? createCancelledResult = null,
        SelectionDialogLaunchDefinition<string, string>? singleItemLaunch = null,
        Func<string, CancellationToken, Task<SelectionDialogCommonIntentParseResult>>? onConfirmInputAsync = null)
        => new(
            onListeningInputAsync ?? ((_, _, _, _) => Task.FromResult(
                new SelectionDialogIntentStep<string>(
                    SelectionDialogPhase.Completed,
                    SelectionDialogCandidateTransition<string>.ClearTerminal(),
                    spokenPrompt: null))),
            onConfirmInputAsync ?? ParseConfirmationInputAsync,
            selectedLaunch ?? CreateLaunch(projectResult: (_, _) => "selected"),
            createCancelledResult ?? ((_, _) => "cancelled"),
            singleItemLaunch);

    internal static SelectionDialogLaunchDefinition<string, string> CreateLaunch(
        Func<SelectionCandidate<string>, SelectionDialogTurnSnapshot<string>, SelectionDialogPrompt>? buildPrompt = null,
        Func<SelectionCandidate<string>, SelectionDialogTurnSnapshot<string>, string>? projectResult = null)
        => new(
            buildPrompt ?? ((_, _) => SelectionDialogPrompt.FromText(null)),
            projectResult ?? ((selected, _) => $"selected:{selected.Item}"));

    internal static string ProjectCancellationReason(
        SelectionDialogCompletionReason reason,
        SelectionDialogTurnSnapshot<string> _)
        => $"cancelled:{reason}";

    internal static Task<SelectionDialogIntentStep<string>> LaunchRecognizedCandidateAsync(
        string transcript,
        SelectionDialogTurnSnapshot<string> snapshot,
        SelectionDialogPrompt? _,
        CancellationToken __)
        => Task.FromResult(CreateSelectionStep(SelectionDialogPhase.Launch, snapshot, transcript, spokenPrompt: null));

    internal static Task<SelectionDialogIntentStep<string>> ConfirmRecognizedCandidateAsync(
        string transcript,
        SelectionDialogTurnSnapshot<string> snapshot,
        SelectionDialogPrompt? _,
        CancellationToken __)
        => Task.FromResult(CreateSelectionStep(SelectionDialogPhase.Confirming, snapshot, transcript, spokenPrompt: null));

    internal static SpeechAssistantTraceContext CreateTrace(ISpeechAssistantTrace? trace, string? correlationId)
        => new(trace, correlationId, SpeechAssistantTraceScope.SelectionDialogRuntime);

    private static Task<SelectionDialogCommonIntentParseResult> ParseConfirmationInputAsync(
        string transcript,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var normalized = CompactForTest(transcript);
        var result = normalized switch
        {
            "ja" or "yes" => new SelectionDialogCommonIntentParseResult(
                SelectionDialogCommonIntent.ConfirmYes),
            "nein" or "no" => new SelectionDialogCommonIntentParseResult(
                SelectionDialogCommonIntent.ConfirmNo),
            "abbrechen" or "cancel" => new SelectionDialogCommonIntentParseResult(
                SelectionDialogCommonIntent.Cancel),
            "hilfe" or "help" => new SelectionDialogCommonIntentParseResult(
                SelectionDialogCommonIntent.Help),
            "wiederholen" or "repeat" => new SelectionDialogCommonIntentParseResult(
                SelectionDialogCommonIntent.Repeat),
            "liste" or "list" => new SelectionDialogCommonIntentParseResult(
                SelectionDialogCommonIntent.List),
            _ when int.TryParse(normalized, out var number) => new SelectionDialogCommonIntentParseResult(
                SelectionDialogCommonIntent.SelectByNumber,
                Number: number),
            _ => new SelectionDialogCommonIntentParseResult(
                SelectionDialogCommonIntent.OpenCandidate,
                TargetName: transcript.Trim())
        };
        return Task.FromResult(result);
    }

    internal static SelectionDialogIntentStep<string> CreateSelectionStep(
        SelectionDialogPhase nextPhase,
        SelectionDialogTurnSnapshot<string> snapshot,
        string selectedItem,
        SelectionDialogPrompt? spokenPrompt)
    {
        var candidate = Assert.Single(
            snapshot.SelectableCandidates.Candidates,
            candidate => string.Equals(candidate.Item, selectedItem, StringComparison.Ordinal));
        Assert.Equal(snapshot.Revision, candidate.Revision);

        return new SelectionDialogIntentStep<string>(
            nextPhase,
            SelectionDialogCandidateTransition<string>.SelectUnique(
                candidate,
                SelectionCandidateResolutionKind.ExactName),
            spokenPrompt);
    }

    internal static SelectionCandidateSnapshot<string> CreateInitialCandidateSnapshot(
        IReadOnlyList<string> items)
    {
        return CreateCandidateMatcher().CreateSnapshot(items, SelectionRevision.Initial);
    }

    private static SelectionCandidateMatcher<string> CreateCandidateMatcher()
    {
        return new SelectionCandidateMatcher<string>(
            static item => item,
            static item => item,
            CompactForTest);
    }

    private static string CompactForTest(string value)
    {
        return string.Concat(value.Where(static character => !char.IsWhiteSpace(character)))
            .ToLowerInvariant();
    }
}
