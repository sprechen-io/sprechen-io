using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

// Prüft den Abbruchbefehl während einer Feldbestätigung über Ausführungsdienst,
// Router und Abbruchhandler. Die Ja-Nein-Entscheidung wird simuliert;
// Spracherkennung, Aktivierungswort und tatsächliche Wiedergabe sind nicht Teil des Tests.
public sealed class FormVoiceCommandConfirmationTurnCancelExecutionTests
{
    [Fact]
    public async Task ExecuteAsync_WhenAnchoredCancelDeclinedDuringConfirmation_AsksSafetyQuestionAndDoesNotCancel()
    {
        var fixture = new FormVoiceCommandConfirmationTurnCancelExecutionFixture(confirmed: false);

        var result = await fixture.ExecuteCancelAsync();

        fixture.VerifySafetyQuestionAsked();
        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        fixture.Telemetry.Verify(t => t.TrackDestructiveCommandResolved(
            fixture.Session,
            GlobalCommandIds.Cancel,
            false,
            false), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WhenAnchoredCancelConfirmedDuringConfirmation_AsksSafetyQuestionThenCancels()
    {
        var fixture = new FormVoiceCommandConfirmationTurnCancelExecutionFixture(confirmed: true);

        var result = await fixture.ExecuteCancelAsync();

        fixture.VerifySafetyQuestionAsked();
        Assert.NotNull(result.DialogResult);
        Assert.True(result.DialogResult.WasCancelled);
        fixture.Telemetry.Verify(t => t.TrackDestructiveCommandResolved(
            fixture.Session,
            GlobalCommandIds.Cancel,
            true,
            false), Times.Once);
    }
}
