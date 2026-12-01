using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantApplicationConfidenceRecoveryCatalog;
using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantConfidenceRecoveryAssertions;
using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantConfidenceRecoveryScenario;
using static Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant.SpeechAssistantSpokenPrompts;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft die Anwendungsauswahl bei unzureichender oder fehlender Erkennungskonfidenz.
/// Die Fälle prüfen kandidatenbezogene Bestätigungen, begrenzte Wiederholungen und Start- oder Abbruchergebnisse anhand von Testdiensten und Ausgabeaufrufen.
/// </summary>
[Collection(SpeechAssistantEndToEndTestCollection.Name)]
public sealed class SpeechAssistantSelectionConfidenceRecoveryEndToEndTests
{
    private const string InitialConfirmation = "Einfaches Beispiel. Ist das richtig?";
    private const string ConfirmationRepeat = "Bitte sagen Sie ja oder nein.";
    private const string LowConfidenceConfirmation = "Ich habe Einfaches Beispiel verstanden. Ist das richtig?";
    private const string ExplicitAuthorization = "Ich habe Ihr „Ja“ verstanden, aber nicht sicher genug, um Einfaches Beispiel zu öffnen. Sagen Sie bitte noch einmal „ja“. Alternativ sagen Sie „Öffnen Sie Einfaches Beispiel“ oder „Nummer 1“. Sie können auch „nein“ oder „abbrechen“ sagen.";
    private const string VerificationUnavailable = "Ich habe Ihr „Ja“ verstanden, konnte die Erkennung aber technisch nicht sicher prüfen. Sagen Sie bitte noch einmal „ja“. Alternativ sagen Sie „Öffnen Sie Einfaches Beispiel“ oder „Nummer 1“. Sie können auch „nein“ oder „abbrechen“ sagen.";
    private const string NotOpenedReselect = "Einfaches Beispiel wurde nicht geöffnet. Wählen Sie erneut per Name oder Nummer.";
    private const string VerificationFailedTerminal = "Bestätigungen können derzeit nicht zuverlässig geprüft werden. Einfaches Beispiel wurde nicht geöffnet. Die Anwendungsauswahl ist beendet.";
    private const string RepairExhaustedTerminal = "Einfaches Beispiel konnte nicht eindeutig bestätigt werden und wurde nicht geöffnet. Die Anwendungsauswahl ist beendet.";
    private const string Launch = "Starte Einfaches Beispiel.";

    [Fact]
    public async Task CatalogDialog_MissingConfirmationConfidenceTwice_SpeaksBoundedVerificationFailureWithoutLaunching()
    {
        var scenario = new SpeechAssistantConfidenceRecoveryScenario();
        var result = await scenario.RunApplicationSelectionAsync(
            Create(ConfirmationPolicy.Always),
            "missing-confirmation-confidence",
            MissingConfirmationConfidenceTwice("eins", 95));

        Assert.True(result.WasCancelled);
        Assert.Equal(DialogCancellationReason.ConfirmationVerificationFailed, result.CancellationReason);
        Assert.Null(result.SelectedApplicationId);
        AssertVerificationFailureCapture(scenario);

        var spoken = scenario.ReadSpokenPrompts();
        AssertVerificationFailurePromptOrder(spoken, InitialConfirmation, VerificationUnavailable, VerificationFailedTerminal);
        Assert.Equal(1, spoken.Count(text => text == VerificationUnavailable));
        Assert.Equal(1, spoken.Count(text => text == VerificationFailedTerminal));
        Assert.DoesNotContain(spoken, text => text.StartsWith("Starte ", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(65)]
    [InlineData(68)]
    [InlineData(82)]
    public async Task CatalogDialog_BoundYesAtConfirmThresholdOrAbove_LaunchesWithoutSecondAuthorization(
        int confirmationConfidence)
    {
        var scenario = new SpeechAssistantConfidenceRecoveryScenario();
        var result = await scenario.RunApplicationSelectionAsync(
            Create(ConfirmationPolicy.Always),
            "collaborative-yes-recovery",
            BoundYes("einfaches beispiel", confirmationConfidence));

        Assert.False(result.WasCancelled);
        Assert.Equal("alpha-target", result.SelectedApplicationId);
        Assert.Equal(SelectedApplicationName, result.SelectedApplicationName);
        AssertBoundYesLaunch(scenario, InitialConfirmation, ExplicitAuthorization, VerificationUnavailable, Launch);
    }

    [Theory]
    [InlineData("öffnen sie komplexes beispiel ja")]
    [InlineData("ja öffnen sie komplexes beispiel")]
    [InlineData("komplexes beispiel ja")]
    [InlineData("ja komplexes beispiel")]
    [InlineData("komplexes ja")]
    [InlineData("ja komplexes")]
    public async Task CatalogDialog_ExplicitAuthorizationWithConflictingTargetAndYes_NeverLaunchesEitherCandidate(
        string conflictingUtterance)
    {
        var scenario = new SpeechAssistantConfidenceRecoveryScenario();
        var result = await scenario.RunApplicationSelectionAsync(
            Create(ConfirmationPolicy.Always),
            "conflicted-candidate-authorization",
            ConflictingAuthorization("einfaches beispiel", conflictingUtterance));

        Assert.False(result.WasCancelled);
        Assert.Equal("alpha-target", result.SelectedApplicationId);
        Assert.Equal(SelectedApplicationName, result.SelectedApplicationName);

        var spoken = scenario.ReadSpokenPrompts();
        AssertConflictingAuthorizationRecovery(
            spoken, InitialConfirmation, ExplicitAuthorization, NotOpenedReselect, Launch, OtherApplicationName);
    }

    [Fact]
    public async Task CatalogDialog_CapturedButEmptyConfirmation_UsesShortReminderThenAcceptsBoundYes()
    {
        var scenario = new SpeechAssistantConfidenceRecoveryScenario();
        var result = await scenario.RunApplicationSelectionAsync(
            Create(ConfirmationPolicy.Always),
            "captured-empty-confirmation-recovery",
            CapturedEmptyConfirmation("einfaches beispiel"));

        Assert.False(result.WasCancelled);
        Assert.Equal("alpha-target", result.SelectedApplicationId);
        AssertCapturedEmptyConfirmationRecovery(scenario, InitialConfirmation, ConfirmationRepeat, ExplicitAuthorization, Launch);
    }

    [Fact]
    public async Task CatalogDialog_ExactCandidateAuthorization_RejectsBelowAndAcceptsAtConfirmThreshold()
    {
        var scenario = new SpeechAssistantConfidenceRecoveryScenario();
        var result = await scenario.RunApplicationSelectionAsync(
            Create(ConfirmationPolicy.Always),
            "candidate-authorization-confidence-floor",
            ExactAuthorizationAtThreshold("einfaches beispiel", "öffnen sie einfaches beispiel"));

        Assert.False(result.WasCancelled);
        Assert.Equal("alpha-target", result.SelectedApplicationId);
        Assert.Equal(SelectedApplicationName, result.SelectedApplicationName);
        Assert.Equal(6, scenario.SpeechInputClient.RecordCallCount);

        var spoken = scenario.ReadSpokenPrompts();
        AssertAuthorizationRecoveryLaunch(
            spoken, InitialConfirmation, ExplicitAuthorization, NotOpenedReselect, Launch);
    }

    [Fact]
    public async Task CatalogDialog_YesWithoutConfidence_AcknowledgesSystemLimitAndAcceptsStableNumber()
    {
        var scenario = new SpeechAssistantConfidenceRecoveryScenario();
        var result = await scenario.RunApplicationSelectionAsync(
            Create(ConfirmationPolicy.Always),
            "missing-confidence-stable-number-recovery",
            ("eins", 95),
            ("ja", null),
            ("eins", 65));

        Assert.False(result.WasCancelled);
        Assert.Equal("alpha-target", result.SelectedApplicationId);
        Assert.Equal(SelectedApplicationName, result.SelectedApplicationName);
        Assert.Equal(3, scenario.SpeechInputClient.RecordCallCount);

        var spoken = scenario.ReadSpokenPrompts();
        var confirmationIndex = FindIndex(spoken, InitialConfirmation);
        var verificationIndex = FindIndex(spoken, VerificationUnavailable, confirmationIndex + 1);
        var launchIndex = FindIndex(spoken, Launch, verificationIndex + 1);

        Assert.True(confirmationIndex >= 0, DescribeCalls(spoken));
        Assert.True(verificationIndex > confirmationIndex, DescribeCalls(spoken));
        Assert.True(launchIndex > verificationIndex, DescribeCalls(spoken));
        Assert.DoesNotContain(spoken[..launchIndex], text => text.StartsWith("Starte ", StringComparison.Ordinal));
    }

    [Fact]
    public async Task CatalogDialog_LowConfidenceSelection_WrongNumberCannotAuthorizeCandidateButExactNumberCan()
    {
        var scenario = new SpeechAssistantConfidenceRecoveryScenario();
        var result = await scenario.RunApplicationSelectionAsync(
            Create(ConfirmationPolicy.Never),
            "candidate-bound-authorization",
            ("eins", 40),
            ("ja", 60),
            ("zwei", 65),
            ("eins", 40),
            ("ja", 60),
            ("eins", 65));

        Assert.False(result.WasCancelled);
        Assert.Equal("alpha-target", result.SelectedApplicationId);
        Assert.Equal(SelectedApplicationName, result.SelectedApplicationName);
        Assert.Equal(6, scenario.SpeechInputClient.RecordCallCount);

        var spoken = scenario.ReadSpokenPrompts();
        var firstLowConfidenceIndex = FindIndex(spoken, LowConfidenceConfirmation);
        var firstAuthorizationIndex = FindIndex(spoken, ExplicitAuthorization, firstLowConfidenceIndex + 1);
        var reselectIndex = FindIndex(spoken, NotOpenedReselect, firstAuthorizationIndex + 1);
        var secondLowConfidenceIndex = FindIndex(spoken, LowConfidenceConfirmation, reselectIndex + 1);
        var secondAuthorizationIndex = FindIndex(spoken, ExplicitAuthorization, secondLowConfidenceIndex + 1);
        var launchIndex = FindIndex(spoken, Launch, secondAuthorizationIndex + 1);

        Assert.True(firstLowConfidenceIndex >= 0, DescribeCalls(spoken));
        Assert.True(firstAuthorizationIndex > firstLowConfidenceIndex, DescribeCalls(spoken));
        Assert.True(reselectIndex > firstAuthorizationIndex, DescribeCalls(spoken));
        Assert.True(secondLowConfidenceIndex > reselectIndex, DescribeCalls(spoken));
        Assert.True(secondAuthorizationIndex > secondLowConfidenceIndex, DescribeCalls(spoken));
        Assert.True(launchIndex > secondAuthorizationIndex, DescribeCalls(spoken));
        Assert.DoesNotContain(
            spoken[..secondAuthorizationIndex],
            text => text.StartsWith("Starte ", StringComparison.Ordinal));
        Assert.DoesNotContain(spoken, text => text == $"Starte {OtherApplicationName}.");
    }

    [Fact]
    public async Task CatalogDialog_BareLowConfidenceYesAcrossFreshCandidates_ReselectsThenEndsWithNeutralRepairTerminal()
    {
        var scenario = new SpeechAssistantConfidenceRecoveryScenario();
        var result = await scenario.RunApplicationSelectionAsync(
            Create(ConfirmationPolicy.Always),
            "application-repair-budget",
            BareLowConfidenceYesAcrossFreshCandidates("einfaches beispiel"));

        Assert.True(result.WasCancelled);
        Assert.Equal(DialogCancellationReason.ConfirmationRepairExhausted, result.CancellationReason);
        Assert.Null(result.SelectedApplicationId);
        Assert.Null(result.SelectedApplicationName);
        Assert.Equal(6, scenario.SpeechInputClient.RecordCallCount);

        var spoken = scenario.ReadSpokenPrompts();
        AssertRepairExhaustedPrompts(
            spoken, InitialConfirmation, ExplicitAuthorization, NotOpenedReselect, RepairExhaustedTerminal);
    }
}
