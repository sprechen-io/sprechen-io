using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmationValuePresenterData;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandConfirmationValuePresenterFixture
{
    internal static FormVoiceCommandConfirmationValuePresenter CreatePresenter(IFormVoiceCommandSpeechService speechService)
        => new(speechService, new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance));

    internal static Task<FormVoiceCommandConfirmationPrompt> BuildWithSpellOutAllowedAsync(
        FormFieldSnapshot field,
        string capturedValue,
        string fallback,
        string isoCode = "de")
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var presenter = CreatePresenter(speechService.Object);
        var turnContext = CreateTurnContext(field, capturedValue, AllowSpellOut, isoCode);
        return presenter.BuildAsync(
            turnContext,
            new FormVoiceCommandConfirmationRequest(fallback),
            CancellationToken.None);
    }

    internal static void AllowSpellOut(Mock<IFormDialogPrivacyReadbackPolicy> privacy)
        => privacy.Setup(p => p.IsSpellOutAllowedInConfirmationAsync("name")).ReturnsAsync(true);

    internal static Task<FormVoiceCommandConfirmationPrompt> BuildProtectedVoiceConfirmationAsync(
        IFormVoiceCommandSpeechService speechService,
        string capturedValue,
        Action<Mock<IFormDialogPrivacyReadbackPolicy>> configurePrivacy)
    {
        var presenter = CreatePresenter(speechService);
        var turnContext = CreateTurnContext(
            CreateField(InputMode.Voice, speakValueInConfirmation: false),
            capturedValue,
            configurePrivacy);
        return presenter.BuildAsync(
            turnContext,
            new FormVoiceCommandConfirmationRequest("fallback"),
            CancellationToken.None);
    }

    internal static FormVoiceCommandFieldTurnContext CreateTurnContext(
        FormFieldSnapshot field,
        string capturedValue,
        Action<Mock<IFormDialogPrivacyReadbackPolicy>> configurePrivacy,
        string isoCode = "de")
    {
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        var values = ImmutableDictionary<string, string>.Empty.Add("name", capturedValue);
        interpreter.Setup(i => i.GetValuesSnapshotAsync()).ReturnsAsync(values);
        var privacy = new Mock<IFormDialogPrivacyReadbackPolicy>(MockBehavior.Strict);
        configurePrivacy(privacy);

        var session = new EvaluationSession("session-test", EvaluationChannel.Voice, "app", "app/current");
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var promptService = new Mock<IFormVoiceCommandPromptService>(MockBehavior.Strict);

        return new FormVoiceCommandFieldTurnContext(
            CreateContext(isoCode),
            interpreter.Object,
            field,
            session,
            new FormVoiceCommandStateTracker(telemetry.Object, session),
            new FormVoiceCommandFieldFeedback(
                new FormVoiceCommandAutoHelpTracker(
                    new VoiceDialogSettings(),
                    promptService.Object,
                    new Mock<IFormVoiceCommandDialogStateTracker>().Object,
                    interpreter.Object,
                    isoCode),
                new FormVoiceCommandUnrecognizedInputEscalationPolicy()),
            privacy.Object);
    }
}
