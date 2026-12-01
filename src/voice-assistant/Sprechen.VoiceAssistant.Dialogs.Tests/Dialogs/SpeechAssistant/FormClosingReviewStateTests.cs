namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormClosingReviewTestCollection.Name)]
public sealed class FormClosingReviewStateTests
{
    [Fact]
    public void ClosingTurn_TraversesProcessSummary_AsARealTurn()
    {
        // Der Abschlussdialog verwendet ProcessSummary. Die protokollierte Abgabe führt zu Submitted.
        var submitting = new FormVoiceCommandFieldGroupPromptState();
        submitting.BeginFieldPrompt("main");
        submitting.BeginClosingReview();
        Assert.Equal(DialogMacroStateIds.ProcessSummary, submitting.CurrentMacroState);
        submitting.RecordSubmitted();
        Assert.Equal(DialogMacroStateIds.Submitted, submitting.CurrentMacroState);

        // Eine Änderungsanforderung führt zurück zum Einstieg der Feldgruppe.
        var changing = new FormVoiceCommandFieldGroupPromptState();
        changing.BeginFieldPrompt("main");
        changing.BeginClosingReview();
        changing.RecordClosingReviewChangeRequested();
        Assert.Equal(DialogMacroStateIds.FieldGroupIntro, changing.CurrentMacroState);
    }

    [Fact]
    public void MidFormSubmit_StillFastForwardsThroughProcessSummary_AsTheSharedPath()
    {
        // Auch eine Abgabe aus der laufenden Feldbearbeitung muss Submitted erreichen.
        // Der Test prüft den Endzustand, nicht die einzelnen Zwischenübergänge.
        var state = new FormVoiceCommandFieldGroupPromptState();
        state.BeginFieldPrompt("main");
        Assert.Equal(DialogMacroStateIds.FieldLoop, state.CurrentMacroState);

        state.RecordSubmitted();

        Assert.Equal(DialogMacroStateIds.Submitted, state.CurrentMacroState);
    }
}
