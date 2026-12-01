using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandSessionFieldWorkFixture
{
    internal static FormVoiceCommandFieldCoordinator CreateCoordinator(
        FormVoiceCommandSessionSurfacePublisher surfacePublisher,
        FormVoiceCommandSessionResultFactory resultFactory,
        Exception? promptException,
        bool successfulSubmission,
        bool cancelled)
    {
        // Im Standardfall löst die Ansage übernommener Werte eine Pause vor der Feldbearbeitung aus.
        // Die Erfolgs- und Abbruchfälle lassen diese Ansage passieren.
        var promptService = new Mock<IFormVoiceCommandPromptService>();
        var sharedAnnouncement = promptService.Setup(p => p.SpeakSharedVariableAnnouncementAsync(
            It.IsAny<ApplicationDescriptor>(),
            It.IsAny<FormDescriptor>(),
            It.IsAny<FormContract>(),
            It.IsAny<ImmutableArray<(string, string?)>>(),
            It.IsAny<string>(),
            It.IsAny<VoiceDialogSettings>(),
            It.IsAny<CancellationToken>()));
        if (successfulSubmission || cancelled)
        {
            sharedAnnouncement.Returns(Task.CompletedTask);
            promptService
                .Setup(p => p.SpeakFormOrientationAsync(
                    It.IsAny<ApplicationDescriptor>(),
                    It.IsAny<FormDescriptor>(),
                    It.IsAny<FormContract>(),
                    It.IsAny<IFormDialogRuntime>(),
                    It.IsAny<string>(),
                    It.IsAny<VoiceDialogSettings>(),
                    It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
        }
        else
        {
            sharedAnnouncement.ThrowsAsync(promptException ?? new VoiceInputPausedException());
        }

        var submissionService = new Mock<IFormVoiceCommandSubmissionService>();
        if (successfulSubmission)
        {
            submissionService
                .Setup(service => service.TrySubmitAsync(
                    It.IsAny<IFormDialogRuntime>(),
                    It.IsAny<FormContract>(),
                    It.IsAny<EvaluationSession>(),
                    It.IsAny<string>(),
                    It.IsAny<VoiceDialogSettings>(),
                    It.IsAny<IFormVoiceCommandDialogStateTracker>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(FormSubmissionResult.Submitted);
        }

        return new FormVoiceCommandFieldCoordinator(
            promptService.Object,
            submissionService.Object,
            cancelled
                ? new CancelledFieldInteractionHandler()
                : successfulSubmission
                    ? new SubmittedFieldInteractionHandler()
                    : new ThrowingFieldInteractionHandler(),
            surfacePublisher,
            resultFactory,
            new FormClosingReviewTurnFlow(
                Mock.Of<IFormVoiceCommandSpeechService>(),
                new FormVoiceCommandGlobalCommandExecutionService(
                    Mock.Of<IEvaluationCommandTelemetry>(),
                    Mock.Of<IFormVoiceCommandGlobalCommandRouter>())));
    }
}
