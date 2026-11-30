using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using System.Collections.Immutable;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionHandlerFactory;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldInteractionEntryPromptFixture
{
    // Kennzeichnet die Einführung zur Mehrfachauswahl, die im Hinweis zur Anzahl fehlt.
    internal const string SetStructureHintMarker = "eine oder mehrere Optionen";

    // Öffnet das gewählte Feld mit neuem Interpreter und Handler, aber dem übergebenen Zustandstracker.
    // Der Sprachmock erfasst den Text vor der Aufnahme und beendet sie mit NoSpeechDetectedException.
    internal static async Task<string> EnterFieldAndCaptureEntryPromptAsync(
        FormContract contract,
        int fieldIndex,
        EvaluationSession session,
        FormVoiceCommandStateTracker stateTracker,
        string isoCode = "de",
        bool allowBargeIn = false)
    {
        var capturedPrompts = new List<string>();
        var telemetry = new Mock<IEvaluationTelemetry>();

        var speechService = new Mock<IFormVoiceCommandSpeechService>();
        speechService.ForwardConfirmationCaptureToValueCapture();
        speechService
            .Setup(s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                isoCode,
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()))
            .Returns<string, string, FormVoiceCommandCaptureSettings, Action, SpeechCaptureTelemetryContext?, RecognitionProfile, SpeechKeyterms?, CancellationToken>(
                (prompt, _, settings, onStartListening, _, _, _, _) =>
                {
                    Assert.Equal(allowBargeIn, settings.VoiceSettings.GetAllowBargeIn());
                    capturedPrompts.Add(prompt);
                    onStartListening();
                    throw new NoSpeechDetectedException();
                });

        var submissionService = new Mock<IFormVoiceCommandSubmissionService>();
        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>();
        router
            .Setup(r => r.TryHandleAsync(
                CommandId.From(GlobalCommandIds.Next),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(VoiceCommandDialogResult.BackToFormSelection(
                "app",
                "current",
                ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase)));

        var handler = CreateFieldInteractionHandler(
            telemetry.Object,
            speechService.Object,
            submissionService.Object,
            router.Object);

        IFormDialogRuntime interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: isoCode,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));
        for (var i = 0; i < fieldIndex; i++)
        {
            Assert.True(await interpreter.TryMoveFocusNextAsync());
        }

        var field = await interpreter.GetFocusedFieldAsync();
        var context = CreateContext(contract, isoCode, new VoiceDialogSettings { MaxRetries = 0, AllowBargeIn = allowBargeIn });
        var autoHelp = new FormVoiceCommandAutoHelpTracker(
            context.VoiceSettings,
            new Mock<IFormVoiceCommandPromptService>().Object,
            new Mock<IFormVoiceCommandDialogStateTracker>().Object,
            interpreter,
            context.IsoCode);

        var turnContext = FormVoiceCommandFieldTurnContextTestExtensions.CreateTurnContext(
            context, interpreter, field, session, stateTracker, autoHelp);
        await handler.HandleAsync(turnContext, CancellationToken.None);

        return Assert.Single(capturedPrompts);
    }
}
