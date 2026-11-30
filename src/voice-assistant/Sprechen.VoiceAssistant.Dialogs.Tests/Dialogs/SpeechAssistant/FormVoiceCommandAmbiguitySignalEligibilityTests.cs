using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandAmbiguityTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandAmbiguitySignalEligibilityTests
{
    private readonly FormVoiceCommandAmbiguitySignalEligibility _eligibility = new();

    [Theory]
    // Die aufgeführten Freitextvarianten dürfen keine zusätzliche Rückfrage
    // zur Unterscheidung von Befehl und Wert freigeben.
    [InlineData(GlobalCommandIds.Next, "weiter", "weiter")]
    [InlineData(GlobalCommandIds.Help, "hilfe", "hilfe")]
    [InlineData(GlobalCommandIds.Cancel, "abbrechen", "abbrechen")]
    [InlineData(GlobalCommandIds.Cancel, "ich moechte das hier abbrechen und neu", "ich moechte das hier abbrechen und neu")]
    [InlineData(GlobalCommandIds.BackToFormSelection, "zurück zur formularauswahl", "zurück zur formularauswahl")]
    [InlineData(GlobalCommandIds.ChangeLanguage, "auf englisch wechseln", "auf englisch wechseln")]
    [InlineData(GlobalCommandIds.Repeat, "meine adresse ist wiederholen strasse 1", "meine adresse ist wiederholen strasse 1")]
    public void IsEligible_ForAnyFreeTextCommandCandidate_ReturnsFalse(
        string parsedCommandId,
        string trimmedTranscript,
        string inputTranscript)
    {
        var context = CreateFreeTextContext();
        var interpretation = CreateAmbiguousTextInterpretation(
            parsedCommandId,
            trimmedTranscript,
            inputTranscript,
            hasExplicitCommandPrefix: false);

        var eligible = _eligibility.IsEligible(context, interpretation);

        Assert.False(eligible);
    }
}
