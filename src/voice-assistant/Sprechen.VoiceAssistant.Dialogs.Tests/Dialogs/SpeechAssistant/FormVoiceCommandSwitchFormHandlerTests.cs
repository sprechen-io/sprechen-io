using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandSwitchFormHandlerTests
{
    [Fact]
    public async Task HandleAsync_WhenPrerequisitesMissing_SpeaksPrompt_AndReturnsBackToFormSelection()
    {
        var (application, currentForm, targetForm) = FormVoiceCommandSwitchFormFixture.CreateApplication();
        var formMatcher = FormVoiceCommandSwitchFormFixture.CreateFormMatcher(application, targetForm);

        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(s => s.SpeakSafeAsync(
                It.Is<string>(text =>
                    text.Contains("Teil 2", StringComparison.Ordinal)
                    && text.Contains("Teil 1", StringComparison.Ordinal)),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var telemetry = new Mock<IEvaluationFormTelemetry>(MockBehavior.Strict);
        telemetry
            .Setup(t => t.TrackNavigationError(
                It.IsAny<EvaluationSession>(),
                NavigationErrorCodes.FormPrerequisitesMissing,
                ConstraintScopes.CrossGroup));

        var handler = FormVoiceCommandSwitchFormFixture.CreateHandler(telemetry.Object, formMatcher.Object, speechService.Object);

        var context = FormVoiceCommandSwitchFormFixture.CreateContext(
            new FormVoiceCommandGlobalCommandRequest(GlobalCommandIds.SwitchForm, IsoCode: "de", Argument: "teil 2"),
            application,
            currentForm);

        var result = await handler.HandleAsync(context, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(VoiceCommandNavigationKind.BackToFormSelection, result.Navigation);
        speechService.VerifyAll();
        telemetry.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WhenPrerequisitesMet_ConfirmsAndReturnsSwitchForm()
    {
        var (application, currentForm, targetForm) = FormVoiceCommandSwitchFormFixture.CreateApplication();
        var formMatcher = FormVoiceCommandSwitchFormFixture.CreateFormMatcher(application, targetForm);

        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        speechService
            .Setup(s => s.ConfirmYesNoAsync(
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<string>(),
                "de",
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var telemetry = new Mock<IEvaluationFormTelemetry>(MockBehavior.Strict);

        var handler = FormVoiceCommandSwitchFormFixture.CreateHandler(telemetry.Object, formMatcher.Object, speechService.Object);

        var context = FormVoiceCommandSwitchFormFixture.CreateContext(
            new FormVoiceCommandGlobalCommandRequest(GlobalCommandIds.SwitchForm, IsoCode: "de", Argument: "teil 2"),
            application,
            currentForm,
            "part1");

        var result = await handler.HandleAsync(context, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(VoiceCommandNavigationKind.SwitchForm, result.Navigation);
        Assert.Equal("part2", result.NavigationFormId);
        speechService.VerifyAll();
        telemetry.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_WhenOpenApplicationsCommand_ReturnsBackToAppSelection()
    {
        var (application, currentForm, _) = FormVoiceCommandSwitchFormFixture.CreateApplication();
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var telemetry = new Mock<IEvaluationFormTelemetry>(MockBehavior.Strict);
        var formMatcher = new Mock<IFormVoiceCommandFormMatcher>(MockBehavior.Strict);

        var handler = FormVoiceCommandSwitchFormFixture.CreateHandler(telemetry.Object, formMatcher.Object, speechService.Object);

        var context = FormVoiceCommandSwitchFormFixture.CreateContext(
            new FormVoiceCommandGlobalCommandRequest(GlobalCommandIds.OpenApplications, IsoCode: "de", Argument: null),
            application,
            currentForm,
            "part1");

        var result = await handler.HandleAsync(context, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(VoiceCommandNavigationKind.BackToAppSelection, result.Navigation);
        speechService.VerifyNoOtherCalls();
        telemetry.VerifyNoOtherCalls();
        formMatcher.VerifyNoOtherCalls();
    }
}
