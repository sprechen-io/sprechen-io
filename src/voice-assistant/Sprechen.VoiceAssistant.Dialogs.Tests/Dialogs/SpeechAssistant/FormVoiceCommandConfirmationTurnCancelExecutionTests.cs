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
        var fixture = FormVoiceCommandConfirmationTurnCancelExecutionFixture.Create(confirmed: false);
        var telemetry = fixture.Telemetry;
        var speechService = fixture.SpeechService;

        var result = await fixture.Service.ExecuteAsync(
            fixture.Context,
            fixture.Interpreter,
            fixture.Session,
            fixture.StateTracker,
            GlobalCommandIds.Cancel,
            argument: null,
            CancellationToken.None);

        speechService.Verify(service => service.ConfirmYesNoAsync(
            It.IsAny<FormVoiceCommandCaptureSettings>(),
            It.IsAny<string>(),
            "de",
            It.IsAny<SpeechCaptureTelemetryContext?>(),
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        Assert.Null(result.DialogResult);
        telemetry.Verify(t => t.TrackDestructiveCommandResolved(
            fixture.Session,
            GlobalCommandIds.Cancel,
            false,
            false), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_WhenAnchoredCancelConfirmedDuringConfirmation_AsksSafetyQuestionThenCancels()
    {
        var fixture = FormVoiceCommandConfirmationTurnCancelExecutionFixture.Create(confirmed: true);
        var telemetry = fixture.Telemetry;
        var speechService = fixture.SpeechService;

        var result = await fixture.Service.ExecuteAsync(
            fixture.Context,
            fixture.Interpreter,
            fixture.Session,
            fixture.StateTracker,
            GlobalCommandIds.Cancel,
            argument: null,
            CancellationToken.None);

        speechService.Verify(service => service.ConfirmYesNoAsync(
            It.IsAny<FormVoiceCommandCaptureSettings>(),
            It.IsAny<string>(),
            "de",
            It.IsAny<SpeechCaptureTelemetryContext?>(),
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.NotNull(result.DialogResult);
        Assert.True(result.DialogResult.WasCancelled);
        telemetry.Verify(t => t.TrackDestructiveCommandResolved(
            fixture.Session,
            GlobalCommandIds.Cancel,
            true,
            false), Times.Once);
    }
}
