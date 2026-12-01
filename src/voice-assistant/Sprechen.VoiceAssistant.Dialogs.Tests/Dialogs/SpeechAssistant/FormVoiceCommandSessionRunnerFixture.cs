using System.Collections.Immutable;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.NameFieldFormTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandSessionRunnerFixture
{
    internal static (
        FormVoiceCommandSessionRunner Runner,
        FormVoiceCommandContext Context,
        Mock<IEvaluationSessionTelemetry> Telemetry,
        EvaluationSession Session,
        Mock<ISpeechCaptureFeedback> SpeechCaptureFeedback,
        Mock<ISpeechAssistantFormSurfaceController> SurfaceController,
        Mock<IFormVoiceCommandSpeechService> TerminalSpeech,
        Mock<IEarconPlayer> Earcon) CreateScenario(
        Exception? promptException = null,
        Exception? runtimeCreateException = null,
        bool successfulSubmission = false,
        bool cancelled = false,
        FormVoiceCommandSessionTelemetryFixture? evaluation = null)
    {
        var contract = CreateMinimalContract();
        var context = CreateContext(contract, new VoiceDialogSettings(), [("name", null)]);
        if (successfulSubmission)
        {
            context = context with
            {
                Selection = context.Selection with
                {
                    VoiceSettings = new VoiceDialogSettings { AutoAdvanceAfterCommit = false },
                },
            };
        }

        // Der echte Interpreter erhält einen vorbelegten Wert, den der Runner auch beim Pausieren im Ergebnis zurückgeben soll.
        var initialValues = ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!cancelled)
        {
            initialValues = initialValues.Add("name", "Max");
        }

        var runtime = new FormInterpreterRuntimeOwner(contract, "de", initialValues);

        var runtimeFactory = new Mock<IFormDialogRuntimeFactory>();
        if (runtimeCreateException is not null)
        {
            runtimeFactory
                .Setup(f => f.Create(
                    It.IsAny<IFormDialogRuntimeContext>(),
                    It.IsAny<string>(),
                    It.IsAny<IFormRuleLoopGuardFeedback>()))
                .Throws(runtimeCreateException);
        }
        else
        {
            runtimeFactory
                .Setup(f => f.Create(
                    It.IsAny<IFormDialogRuntimeContext>(),
                    It.IsAny<string>(),
                    It.IsAny<IFormRuleLoopGuardFeedback>()))
                .Returns(runtime);
        }

        evaluation ??= new FormVoiceCommandSessionTelemetryFixture();
        var formTelemetry = new Mock<IEvaluationFormTelemetry>();
        var feedback = new FormVoiceCommandSessionFeedbackFixture();

        var resultFactory = new FormVoiceCommandSessionResultFactory();
        var speechCaptureFeedback = new Mock<ISpeechCaptureFeedback>(MockBehavior.Strict);
        var fieldCoordinator = FormVoiceCommandSessionFieldWorkFixture.CreateCoordinator(
            feedback.SurfacePublisher,
            resultFactory,
            promptException,
            successfulSubmission,
            cancelled);

        var runner = new FormVoiceCommandSessionRunner(
            new FormVoiceCommandSessionLifecycle(
                evaluation.Telemetry.Object,
                formTelemetry.Object,
                speechCaptureFeedback.Object,
                runtimeFactory.Object,
                feedback.SurfacePublisher,
                feedback.TerminalFeedbackOwner),
            feedback.SurfacePublisher,
            fieldCoordinator,
            resultFactory,
            NullLogger<FormVoiceCommandSessionRunner>.Instance);

        return (runner, context, evaluation.Telemetry, evaluation.Session, speechCaptureFeedback,
            feedback.SurfaceController, feedback.TerminalSpeech, feedback.Earcon);
    }
}
