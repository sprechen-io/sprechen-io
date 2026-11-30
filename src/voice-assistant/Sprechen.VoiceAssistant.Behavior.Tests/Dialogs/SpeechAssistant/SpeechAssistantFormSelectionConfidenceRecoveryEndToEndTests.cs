using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantConfidenceRecoveryAssertions;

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

    private static readonly TimeSpan EndToEndTimeout = TimeSpan.FromSeconds(10);

    [Theory]
    [InlineData(65)]
    [InlineData(68)]
    [InlineData(82)]
    public async Task FormDialog_BoundYesAtConfirmThresholdOrAbove_LaunchesWithoutSecondAuthorization(
        int confirmationConfidence)
    {
        var scenario = new SpeechAssistantConfidenceRecoveryScenario();
        var dialog = CreateFormSelectionDialog(scenario);

        await scenario.EnqueueUtterancesAsync(
            ("einfaches formular", 88),
            ("ja", confirmationConfidence));

        using var cts = new CancellationTokenSource(EndToEndTimeout);
        var result = await dialog.ExecuteAsync(
            "de",
            ApplicationId,
            "form-candidate-authorization",
            [],
            cts.Token);

        Assert.False(result.WasCancelled);
        Assert.Equal(SelectedFormId, result.SelectedFormId);
        Assert.Equal(SelectedFormName, result.SelectedFormName);
        Assert.Equal(2, scenario.SpeechInputClient.RecordCallCount);
        Assert.Equal(
            [
                SpeechCaptureMode.Listening,
                SpeechCaptureMode.ShortConfirmation
            ],
            scenario.SpeechInputClient.RecordModes);

        var spoken = scenario.ReadSpokenPrompts();
        var confirmationIndex = FindIndex(spoken, InitialConfirmation);
        var launchIndex = FindIndex(spoken, Launch, confirmationIndex + 1);

        Assert.True(confirmationIndex >= 0, DescribeCalls(spoken));
        Assert.True(launchIndex > confirmationIndex, DescribeCalls(spoken));
        Assert.DoesNotContain(spoken, text => text == ExplicitAuthorization);
        Assert.DoesNotContain(spoken, text => text == VerificationUnavailable);
        Assert.DoesNotContain(
            spoken[..launchIndex],
            text => text.StartsWith("Starte ", StringComparison.Ordinal));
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
        var dialog = CreateFormSelectionDialog(scenario);

        await scenario.EnqueueUtterancesAsync(
            ("einfaches formular", 88),
            ("ja", 64),
            (conflictingUtterance, 100),
            ("einfaches formular", 88),
            ("ja", 68));

        using var cts = new CancellationTokenSource(EndToEndTimeout);
        var result = await dialog.ExecuteAsync(
            "de",
            ApplicationId,
            "form-conflicted-candidate-authorization",
            [],
            cts.Token);

        Assert.False(result.WasCancelled);
        Assert.Equal(SelectedFormId, result.SelectedFormId);
        Assert.Equal(SelectedFormName, result.SelectedFormName);

        var spoken = scenario.ReadSpokenPrompts();
        var firstConfirmationIndex = FindIndex(spoken, InitialConfirmation);
        var authorizationIndex = FindIndex(spoken, ExplicitAuthorization, firstConfirmationIndex + 1);
        var reselectIndex = FindIndex(spoken, NotOpenedReselect, authorizationIndex + 1);
        var secondConfirmationIndex = FindIndex(spoken, InitialConfirmation, reselectIndex + 1);
        var launchIndex = FindIndex(spoken, Launch, secondConfirmationIndex + 1);

        Assert.True(firstConfirmationIndex >= 0, DescribeCalls(spoken));
        Assert.True(authorizationIndex > firstConfirmationIndex, DescribeCalls(spoken));
        Assert.True(reselectIndex > authorizationIndex, DescribeCalls(spoken));
        Assert.True(secondConfirmationIndex > reselectIndex, DescribeCalls(spoken));
        Assert.True(launchIndex > secondConfirmationIndex, DescribeCalls(spoken));
        Assert.DoesNotContain(spoken[..secondConfirmationIndex], text => text.StartsWith("Starte ", StringComparison.Ordinal));
        Assert.DoesNotContain(spoken, text => text == $"Starte {OtherFormName}.");
    }

    [Fact]
    public async Task FormDialog_CapturedButEmptyConfirmation_UsesShortReminderThenAcceptsBoundYes()
    {
        var scenario = new SpeechAssistantConfidenceRecoveryScenario();
        var dialog = CreateFormSelectionDialog(scenario);

        await scenario.EnqueueUtterancesAsync(
            ("einfaches formular", 88),
            (string.Empty, null),
            (string.Empty, null),
            (string.Empty, null),
            ("ja", 68));

        using var cts = new CancellationTokenSource(EndToEndTimeout);
        var result = await dialog.ExecuteAsync(
            "de",
            ApplicationId,
            "form-captured-empty-confirmation-recovery",
            [],
            cts.Token);

        Assert.False(result.WasCancelled);
        Assert.Equal(SelectedFormId, result.SelectedFormId);
        Assert.Equal(5, scenario.SpeechInputClient.RecordCallCount);
        Assert.Equal(
            [
                SpeechCaptureMode.Listening,
                SpeechCaptureMode.ShortConfirmation,
                SpeechCaptureMode.ShortConfirmation,
                SpeechCaptureMode.ShortConfirmation,
                SpeechCaptureMode.ShortConfirmation
            ],
            scenario.SpeechInputClient.RecordModes);

        var spoken = scenario.ReadSpokenPrompts();
        var confirmationIndex = FindIndex(spoken, InitialConfirmation);
        var reminderIndex = FindIndex(spoken, ConfirmationRepeat, confirmationIndex + 1);
        var launchIndex = FindIndex(spoken, Launch, reminderIndex + 1);

        Assert.True(confirmationIndex >= 0, DescribeCalls(spoken));
        Assert.True(reminderIndex > confirmationIndex, DescribeCalls(spoken));
        Assert.True(launchIndex > reminderIndex, DescribeCalls(spoken));
        Assert.Equal(1, spoken.Count(text => text == ConfirmationRepeat));
        Assert.DoesNotContain(spoken, text => text == ExplicitAuthorization);
    }

    [Fact]
    public async Task FormDialog_ExactCandidateAuthorization_RejectsBelowAndAcceptsAtConfirmThreshold()
    {
        var scenario = new SpeechAssistantConfidenceRecoveryScenario();
        var dialog = CreateFormSelectionDialog(scenario);

        await scenario.EnqueueUtterancesAsync(
            ("einfaches formular", 88),
            ("ja", 64),
            ("öffnen sie einfaches formular", 64),
            ("einfaches formular", 88),
            ("ja", 64),
            ("öffnen sie einfaches formular", 65));

        using var cts = new CancellationTokenSource(EndToEndTimeout);
        var result = await dialog.ExecuteAsync(
            "de",
            ApplicationId,
            "form-candidate-authorization-confidence-floor",
            [],
            cts.Token);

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
        var firstConfirmationIndex = FindIndex(spoken, InitialConfirmation);
        var firstAuthorizationIndex = FindIndex(spoken, ExplicitAuthorization, firstConfirmationIndex + 1);
        var reselectIndex = FindIndex(spoken, NotOpenedReselect, firstAuthorizationIndex + 1);
        var secondConfirmationIndex = FindIndex(spoken, InitialConfirmation, reselectIndex + 1);
        var secondAuthorizationIndex = FindIndex(spoken, ExplicitAuthorization, secondConfirmationIndex + 1);
        var launchIndex = FindIndex(spoken, Launch, secondAuthorizationIndex + 1);

        Assert.True(firstConfirmationIndex >= 0, DescribeCalls(spoken));
        Assert.True(firstAuthorizationIndex > firstConfirmationIndex, DescribeCalls(spoken));
        Assert.True(reselectIndex > firstAuthorizationIndex, DescribeCalls(spoken));
        Assert.True(secondConfirmationIndex > reselectIndex, DescribeCalls(spoken));
        Assert.True(secondAuthorizationIndex > secondConfirmationIndex, DescribeCalls(spoken));
        Assert.True(launchIndex > secondAuthorizationIndex, DescribeCalls(spoken));
        Assert.DoesNotContain(
            spoken[..launchIndex],
            text => text.StartsWith("Starte ", StringComparison.Ordinal));
    }

    [Fact]
    public async Task FormDialog_MissingConfirmationConfidenceTwice_EndsWithFormTerminalWithoutLaunch()
    {
        var scenario = new SpeechAssistantConfidenceRecoveryScenario();
        var dialog = CreateFormSelectionDialog(scenario);

        await scenario.EnqueueUtterancesAsync(
            ("einfaches formular", 88),
            ("ja", null),
            ("ja", null));

        using var cts = new CancellationTokenSource(EndToEndTimeout);
        var result = await dialog.ExecuteAsync(
            "de",
            ApplicationId,
            "form-missing-confirmation-confidence",
            [],
            cts.Token);

        Assert.True(result.WasCancelled);
        Assert.Equal(DialogCancellationReason.ConfirmationVerificationFailed, result.CancellationReason);
        Assert.Null(result.SelectedFormId);
        Assert.Null(result.SelectedFormName);
        Assert.Equal(3, scenario.SpeechInputClient.RecordCallCount);
        Assert.Equal(
            [
                SpeechCaptureMode.Listening,
                SpeechCaptureMode.ShortConfirmation,
                SpeechCaptureMode.ShortConfirmation
            ],
            scenario.SpeechInputClient.RecordModes);

        var spoken = scenario.ReadSpokenPrompts();
        var confirmationIndex = FindIndex(spoken, InitialConfirmation);
        var verificationIndex = FindIndex(spoken, VerificationUnavailable, confirmationIndex + 1);
        var terminalIndex = FindIndex(spoken, VerificationFailedTerminal, verificationIndex + 1);

        Assert.True(confirmationIndex >= 0, DescribeCalls(spoken));
        Assert.True(verificationIndex > confirmationIndex, DescribeCalls(spoken));
        Assert.True(terminalIndex > verificationIndex, DescribeCalls(spoken));
        Assert.DoesNotContain(spoken, text => text.StartsWith("Starte ", StringComparison.Ordinal));
    }

    [Fact]
    public async Task FormDialog_BareLowConfidenceYesAcrossFreshCandidates_ReselectsThenEndsWithNeutralRepairTerminal()
    {
        var scenario = new SpeechAssistantConfidenceRecoveryScenario();
        var dialog = CreateFormSelectionDialog(scenario);

        await scenario.EnqueueUtterancesAsync(
            ("einfaches formular", 88),
            ("ja", 64),
            ("ja", 64),
            ("einfaches formular", 88),
            ("ja", 64),
            ("ja", 64));

        using var cts = new CancellationTokenSource(EndToEndTimeout);
        var result = await dialog.ExecuteAsync(
            "de",
            ApplicationId,
            "form-repair-budget",
            [],
            cts.Token);

        Assert.True(result.WasCancelled);
        Assert.Equal(DialogCancellationReason.ConfirmationRepairExhausted, result.CancellationReason);
        Assert.Null(result.SelectedFormId);
        Assert.Null(result.SelectedFormName);
        Assert.Equal(6, scenario.SpeechInputClient.RecordCallCount);

        var spoken = scenario.ReadSpokenPrompts();
        AssertRepairExhaustedPrompts(
            spoken, InitialConfirmation, ExplicitAuthorization, NotOpenedReselect, RepairExhaustedTerminal);
    }

    private static FormSelectionDialog CreateFormSelectionDialog(SpeechAssistantConfidenceRecoveryScenario scenario)
    {
        return scenario.CreateFormDialog(
            ApplicationId,
            (SelectedFormId, SelectedFormName),
            ("beta-complex", "Komplexes Formular"));
    }
}
