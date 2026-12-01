using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantConfidenceRecoveryAssertions;
using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantConfidenceRecoveryScenario;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft Bestätigung und begrenzte Wiederholungen der Formularauswahl bei unzureichender oder fehlender Erkennungskonfidenz.
/// Die Tests erfassen Ausgabeaufrufe, Aufnahmemodi und Ergebniszustände mit Testdiensten; echte Audiowiedergabe wird nicht geprüft.
/// </summary>
[Collection(SpeechAssistantEndToEndTestCollection.Name)]
public sealed class SpeechAssistantFormSelectionConfidenceRecoveryEndToEndTests
{
    private const string ApplicationId = "test-app";
    private const string SelectedFormId = "alpha-simple";
    private const string SelectedFormName = "Einfaches Formular";
    private const string OtherFormName = "Komplexes Formular";
    private const string InitialConfirmation = "Einfaches Formular. Ist das richtig?";
    private const string ConfirmationRepeat = "Bitte sagen Sie ja oder nein.";
    private const string ExplicitAuthorization = "Ich habe Ihr „Ja“ verstanden, aber nicht sicher genug, um Einfaches Formular zu öffnen. Sagen Sie bitte noch einmal „ja“. Alternativ sagen Sie „Öffnen Sie Einfaches Formular“ oder „Nummer 1“. Sie können auch „nein“ oder „abbrechen“ sagen.";
    private const string VerificationUnavailable = "Ich habe Ihr „Ja“ verstanden, konnte die Erkennung aber technisch nicht sicher prüfen. Sagen Sie bitte noch einmal „ja“. Alternativ sagen Sie „Öffnen Sie Einfaches Formular“ oder „Nummer 1“. Sie können auch „nein“ oder „abbrechen“ sagen.";
    private const string NotOpenedReselect = "Das Formular Einfaches Formular wurde nicht geöffnet. Wählen Sie erneut per Name oder Nummer, oder sagen Sie „abbrechen“.";
    private const string VerificationFailedTerminal = "Bestätigungen können derzeit nicht zuverlässig geprüft werden. Das Formular Einfaches Formular wurde nicht geöffnet. Die Formularauswahl ist beendet.";
    private const string RepairExhaustedTerminal = "Das Formular Einfaches Formular konnte nicht eindeutig bestätigt werden und wurde nicht geöffnet. Die Formularauswahl ist beendet.";
    private const string Launch = "Starte Einfaches Formular.";

    [Theory]
    [InlineData(65)]
    [InlineData(68)]
    [InlineData(82)]
    public async Task FormDialog_BoundYesAtConfirmThresholdOrAbove_LaunchesWithoutSecondAuthorization(
        int confirmationConfidence)
    {
        var scenario = new SpeechAssistantConfidenceRecoveryScenario();
        var result = await RunFormSelectionAsync(
            scenario,
            "form-candidate-authorization",
            BoundYes("einfaches formular", confirmationConfidence));

        Assert.False(result.WasCancelled);
        Assert.Equal(SelectedFormId, result.SelectedFormId);
        Assert.Equal(SelectedFormName, result.SelectedFormName);
        AssertBoundYesLaunch(scenario, InitialConfirmation, ExplicitAuthorization, VerificationUnavailable, Launch);
    }

    [Theory]
    [InlineData("öffnen sie komplexes formular ja")]
    [InlineData("ja öffnen sie komplexes formular")]
    [InlineData("komplexes formular ja")]
    [InlineData("ja komplexes formular")]
    [InlineData("komplexes ja")]
    [InlineData("ja komplexes")]
    public async Task FormDialog_ExplicitAuthorizationWithConflictingTargetAndYes_NeverLaunchesEitherCandidate(
        string conflictingUtterance)
    {
        var scenario = new SpeechAssistantConfidenceRecoveryScenario();
        var result = await RunFormSelectionAsync(
            scenario,
            "form-conflicted-candidate-authorization",
            ConflictingAuthorization("einfaches formular", conflictingUtterance));

        Assert.False(result.WasCancelled);
        Assert.Equal(SelectedFormId, result.SelectedFormId);
        Assert.Equal(SelectedFormName, result.SelectedFormName);

        var spoken = scenario.ReadSpokenPrompts();
        AssertConflictingAuthorizationRecovery(
            spoken, InitialConfirmation, ExplicitAuthorization, NotOpenedReselect, Launch, OtherFormName);
    }

    [Fact]
    public async Task FormDialog_CapturedButEmptyConfirmation_UsesShortReminderThenAcceptsBoundYes()
    {
        var scenario = new SpeechAssistantConfidenceRecoveryScenario();
        var result = await RunFormSelectionAsync(
            scenario,
            "form-captured-empty-confirmation-recovery",
            CapturedEmptyConfirmation("einfaches formular"));

        Assert.False(result.WasCancelled);
        Assert.Equal(SelectedFormId, result.SelectedFormId);
        AssertCapturedEmptyConfirmationRecovery(scenario, InitialConfirmation, ConfirmationRepeat, ExplicitAuthorization, Launch);
    }

    [Fact]
    public async Task FormDialog_ExactCandidateAuthorization_RejectsBelowAndAcceptsAtConfirmThreshold()
    {
        var scenario = new SpeechAssistantConfidenceRecoveryScenario();
        var result = await RunFormSelectionAsync(
            scenario,
            "form-candidate-authorization-confidence-floor",
            ExactAuthorizationAtThreshold("einfaches formular", "öffnen sie einfaches formular"));

        Assert.False(result.WasCancelled);
        Assert.Equal(SelectedFormId, result.SelectedFormId);
        Assert.Equal(SelectedFormName, result.SelectedFormName);
        Assert.Equal(6, scenario.SpeechInputClient.RecordCallCount);
        Assert.Equal(
            [
                SpeechCaptureMode.Listening,
                SpeechCaptureMode.ShortConfirmation,
                SpeechCaptureMode.ShortConfirmation,
                SpeechCaptureMode.Listening,
                SpeechCaptureMode.ShortConfirmation,
                SpeechCaptureMode.ShortConfirmation
            ],
            scenario.SpeechInputClient.RecordModes);

        var spoken = scenario.ReadSpokenPrompts();
        AssertAuthorizationRecoveryLaunch(
            spoken, InitialConfirmation, ExplicitAuthorization, NotOpenedReselect, Launch);
    }

    [Fact]
    public async Task FormDialog_MissingConfirmationConfidenceTwice_EndsWithFormTerminalWithoutLaunch()
    {
        var scenario = new SpeechAssistantConfidenceRecoveryScenario();
        var result = await RunFormSelectionAsync(
            scenario,
            "form-missing-confirmation-confidence",
            MissingConfirmationConfidenceTwice("einfaches formular", 88));

        Assert.True(result.WasCancelled);
        Assert.Equal(DialogCancellationReason.ConfirmationVerificationFailed, result.CancellationReason);
        Assert.Null(result.SelectedFormId);
        Assert.Null(result.SelectedFormName);
        AssertVerificationFailureCapture(scenario);

        var spoken = scenario.ReadSpokenPrompts();
        AssertVerificationFailurePromptOrder(spoken, InitialConfirmation, VerificationUnavailable, VerificationFailedTerminal);
        Assert.DoesNotContain(spoken, text => text.StartsWith("Starte ", StringComparison.Ordinal));
    }

    [Fact]
    public async Task FormDialog_BareLowConfidenceYesAcrossFreshCandidates_ReselectsThenEndsWithNeutralRepairTerminal()
    {
        var scenario = new SpeechAssistantConfidenceRecoveryScenario();
        var result = await RunFormSelectionAsync(
            scenario,
            "form-repair-budget",
            BareLowConfidenceYesAcrossFreshCandidates("einfaches formular"));

        Assert.True(result.WasCancelled);
        Assert.Equal(DialogCancellationReason.ConfirmationRepairExhausted, result.CancellationReason);
        Assert.Null(result.SelectedFormId);
        Assert.Null(result.SelectedFormName);
        Assert.Equal(6, scenario.SpeechInputClient.RecordCallCount);

        var spoken = scenario.ReadSpokenPrompts();
        AssertRepairExhaustedPrompts(
            spoken, InitialConfirmation, ExplicitAuthorization, NotOpenedReselect, RepairExhaustedTerminal);
    }

    private static Task<FormSelectionDialogResult> RunFormSelectionAsync(
        SpeechAssistantConfidenceRecoveryScenario scenario,
        string interactionId,
        params (string Text, int? ConfidencePercent)[] utterances)
    {
        return scenario.RunFormSelectionAsync(
            ApplicationId,
            [(SelectedFormId, SelectedFormName), ("beta-complex", OtherFormName)],
            interactionId,
            utterances);
    }
}
