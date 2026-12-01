using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft, dass ein nicht möglicher Rücksprung genau eine modellierte
/// Rückmeldung anfordert und einen Navigationsfehler meldet.
/// Eine tatsächlich hörbare Wiedergabe ist nicht Bestandteil dieser Tests.
/// </summary>
public sealed class FormVoiceCommandBackBoundaryFeedbackTests
{
    [Fact]
    public async Task Back_WhenTheMoveFails_SpeaksTheModeledUnavailabilityExactlyOnce()
    {
        var fixture = FormVoiceCommandBackBoundaryFeedbackFixture.Create(canMoveBack: false);
        var telemetry = fixture.Telemetry;
        var speechService = fixture.SpeechService;
        var context = fixture.CreateContext();
        var session = context.Session;

        var result = await fixture.Handler.HandleAsync(context, CancellationToken.None);

        Assert.Null(result);
        telemetry.Verify(
            t => t.TrackNavigationError(session, NavigationErrorCodes.CannotMoveBack, ConstraintScopes.CrossGroup),
            Times.Once);
        speechService.Verify(
            s => s.SpeakSafeAsync(
                ModeledPrompt(FormDialogPromptIds.BackUnavailable),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        speechService.Verify(
            s => s.SpeakSafeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Back_WhenTheMoveSucceeds_SaysNothingAndReportsNoNavigationError()
    {
        var fixture = FormVoiceCommandBackBoundaryFeedbackFixture.Create(canMoveBack: true);
        var telemetry = fixture.Telemetry;
        var speechService = fixture.SpeechService;

        await fixture.Handler.HandleAsync(fixture.CreateContext(), CancellationToken.None);

        speechService.Verify(
            s => s.SpeakSafeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()),
            Times.Never);
        telemetry.Verify(
            t => t.TrackNavigationError(It.IsAny<EvaluationSession>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task Back_WhenTheAddressingIsInformal_SpeaksTheInformalVariant()
    {
        var fixture = FormVoiceCommandBackBoundaryFeedbackFixture.Create(canMoveBack: false);
        var speechService = fixture.SpeechService;
        var informalSettings = new VoiceDialogSettings { PolitenessLevel = PolitenessLevel.Informal };

        await fixture.Handler.HandleAsync(fixture.CreateContext(informalSettings), CancellationToken.None);

        var informalText = ModeledPrompt(FormDialogPromptIds.BackUnavailable + ".informal");
        Assert.NotEqual(informalText, ModeledPrompt(FormDialogPromptIds.BackUnavailable));
        speechService.Verify(
            s => s.SpeakSafeAsync(informalText, "de", informalSettings, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Back_WhenRepeated_SpeaksOncePerCommandInsteadOfScalingWithTheAttempts()
    {
        var fixture = FormVoiceCommandBackBoundaryFeedbackFixture.Create(canMoveBack: false);
        var speechService = fixture.SpeechService;

        for (var attempt = 0; attempt < 3; attempt++)
        {
            await fixture.Handler.HandleAsync(fixture.CreateContext(), CancellationToken.None);
        }

        speechService.Verify(
            s => s.SpeakSafeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()),
            Times.Exactly(3));
    }

    [Fact]
    public async Task Back_WhenTheMoveFails_KeepsTheCancellationWithTheCallerAndTouchesNoValue()
    {
        var fixture = FormVoiceCommandBackBoundaryFeedbackFixture.Create(canMoveBack: false);
        var speechService = fixture.SpeechService;
        var interpreter = fixture.Interpreter;
        using var cancellation = new CancellationTokenSource();

        await fixture.Handler.HandleAsync(fixture.CreateContext(), cancellation.Token);

        speechService.Verify(
            s => s.SpeakSafeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<VoiceDialogSettings>(), cancellation.Token),
            Times.Once);
        interpreter.Verify(i => i.TryMoveFocusBackAsync(), Times.Once);
        interpreter.VerifyNoOtherCalls();
    }

    private static string ModeledPrompt(string promptId)
    {
        Assert.True(
            VoiceInterfaceModelCatalog.Resources.TryGetPromptTemplate(promptId, "de", out var template),
            $"Der Ansagekatalog führt '{promptId}' nicht in 'de'.");
        return template;
    }
}
