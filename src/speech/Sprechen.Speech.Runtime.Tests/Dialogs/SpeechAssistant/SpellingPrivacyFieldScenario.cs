using System.Collections.Immutable;
using Moq;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SpellingPrivacyFieldScenario
{
    public static async Task<DriveResult> DriveAsync(
        string isoCode,
        PrivacyClass? privacyClass,
        FeedbackLog feedback,
        bool confirmReadbackOptIn = false)
    {
        var session = new EvaluationSession("secret-session", EvaluationChannel.Voice, "app", "form-1");
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);

        var speechService = SpellingPrivacySpeechTestDouble.Create(isoCode, feedback, confirmReadbackOptIn);
        var earcon = new Mock<IEarconPlayer>(MockBehavior.Loose);
        earcon
            .Setup(e => e.PlayAsync(It.IsAny<EarconId>(), It.IsAny<CancellationToken>()))
            .Returns<EarconId, CancellationToken>((id, _) =>
            {
                feedback.RecordEarcon(id);
                return ValueTask.CompletedTask;
            });

        var handler = FormVoiceCommandFieldInteractionTestFactory.CreateForSpelling(
            telemetry.Object,
            speechService,
            CreateSubmitCommandRouter(),
            earcon.Object);

        var context = SpellingFormTestContext.CreateContext(privacyClass, isoCode);
        var interpreter = SpellingFormTestContext.CreateInterpreter(context);
        var stateTracker = SpellingFormTestContext.StartFieldListening(telemetry.Object, session);
        var autoHelp = new FormVoiceCommandAutoHelpTracker(
            context.VoiceSettings,
            new Mock<IFormVoiceCommandPromptService>(MockBehavior.Loose).Object,
            stateTracker,
            interpreter,
            context.IsoCode);

        var field = await interpreter.GetFocusedFieldAsync();

        // Die bevorzugte Buchstabierung des geheimen Feldes ist nicht verfügbar;
        // nach der Auflösung verhindert die Eingabeprüfung die Aufnahme. Die übrigen Fälle behalten Buchstabierung.
        Assert.Equal(privacyClass == PrivacyClass.Secret ? InputMode.Voice : InputMode.Spelling, field.InputMode);

        await handler.HandleAsync(
            new FormVoiceCommandFieldTurnContext(
                context,
                interpreter,
                field,
                session,
                stateTracker,
                autoHelp,
                new FormVoiceCommandUnrecognizedInputEscalationPolicy(),
                interpreter as IFormDialogPrivacyReadbackPolicy ?? Mock.Of<IFormDialogPrivacyReadbackPolicy>()),
            CancellationToken.None);

        var values = await interpreter.GetValuesSnapshotAsync();
        return new DriveResult(values.TryGetValue("name", out var committed) ? committed : null);
    }

    private static IFormVoiceCommandGlobalCommandRouter CreateSubmitCommandRouter()
    {
        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Loose);
        router
            .Setup(r => r.TryHandleAsync(
                It.Is<CommandId>(commandId => commandId == GlobalCommandIds.Submit),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(VoiceCommandDialogResult.Submitted(
                "app",
                FormId.From("current"),
                ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase)));

        return router.Object;
    }
}
