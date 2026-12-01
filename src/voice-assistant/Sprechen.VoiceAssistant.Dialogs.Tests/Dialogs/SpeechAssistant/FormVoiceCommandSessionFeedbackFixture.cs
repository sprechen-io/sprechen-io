using Moq;
using Sprechen.Contracts.FormSurfaces;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormSurfaces;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormVoiceCommandSessionFeedbackFixture
{
    internal Mock<ISpeechAssistantFormSurfaceController> SurfaceController { get; }

    internal FormVoiceCommandSessionSurfacePublisher SurfacePublisher { get; }

    internal Mock<IFormVoiceCommandSpeechService> TerminalSpeech { get; }

    internal Mock<IEarconPlayer> Earcon { get; }

    internal FormVoiceCommandTerminalFeedbackOwner TerminalFeedbackOwner { get; }

    internal FormVoiceCommandSessionFeedbackFixture()
    {
        var surfaceDefinitionBuilder = new Mock<IFormSurfaceDefinitionBuilder>();
        surfaceDefinitionBuilder
            .Setup(b => b.BuildFormSurfaceDefinition(
                It.IsAny<FormContract>(),
                It.IsAny<string>(),
                It.IsAny<PolitenessLevel>()))
            .Returns(new FormSurfaceDefinition(
                "main",
                new Dictionary<string, FormSurfaceFieldGroupInfo>(StringComparer.OrdinalIgnoreCase),
                []));

        SurfaceController = new Mock<ISpeechAssistantFormSurfaceController>();
        SurfaceController
            .Setup(controller => controller.BeginSession())
            .Returns(new FormSurfacePublicationSession(1, Guid.NewGuid()));
        SurfaceController
            .Setup(controller => controller.TryPublishActive(
                It.IsAny<FormSurfacePublicationSession>(),
                It.IsAny<SpeechAssistantFormSurfaceView>()))
            .Returns(true);
        SurfaceController
            .Setup(controller => controller.TryPublishTerminal(
                It.IsAny<FormSurfacePublicationSession>(),
                It.IsAny<SpeechAssistantFormSurfaceView>()))
            .Returns(true);
        SurfacePublisher = new FormVoiceCommandSessionSurfacePublisher(
            surfaceDefinitionBuilder.Object,
            new SpeechAssistantFormSurfacePublication(
                new FormSurfaceSnapshotAssembler(),
                SurfaceController.Object));

        TerminalSpeech = new Mock<IFormVoiceCommandSpeechService>();
        TerminalSpeech
            .Setup(speech => speech.SpeakSafeAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        Earcon = new Mock<IEarconPlayer>();
        Earcon
            .Setup(player => player.PlayAsync(It.IsAny<EarconId>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        TerminalFeedbackOwner = new FormVoiceCommandTerminalFeedbackOwner(
            TerminalSpeech.Object,
            Earcon.Object,
            new FormVoiceCommandTerminalWorkLifetime());
    }

    internal static void AssertNoTerminalAudio(
        Mock<IFormVoiceCommandSpeechService> speech,
        Mock<IEarconPlayer> earcon)
    {
        Assert.Empty(speech.Invocations);
        Assert.Empty(earcon.Invocations);
    }
}
