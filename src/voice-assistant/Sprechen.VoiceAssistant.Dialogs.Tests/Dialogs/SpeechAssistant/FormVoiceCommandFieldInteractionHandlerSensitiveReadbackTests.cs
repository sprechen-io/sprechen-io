using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionHandlerFactory;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionSpeechFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionTestTelemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldInteractionHandlerTests))]
public sealed class FormVoiceCommandFieldInteractionHandlerSensitiveReadbackTests
{
    [Fact]
    public async Task HandleAsync_WhenReadbackOptInRequired_RequestsConsentAndReadsValue()
    {
        var speechService = CreateStrictSpeechWithConfirmationForwarding();
        var transcripts = CreateSensitiveNameTranscripts();
        SetupQueuedValueCapture(speechService, transcripts);
        AllowGermanFeedback(speechService, FormInputFeedbackPromptBuilder.GetSilentInputOfferPrompt("de", null));
        SetupReadbackConsent(
            speechService,
            accepted: true,
            prompt: FormInputFeedbackPromptBuilder.GetReadbackOptInPrompt("de", "Name", PolitenessLevel.Formal));

        var (turn, handler) = CreateSensitiveReadbackTurn(speechService.Object);

        var result = await turn.RunAsync(handler);

        await turn.AssertSubmittedNameAsync(result, "Geheimwert");
    }

    [Fact]
    public async Task HandleAsync_WhenSensitiveReadbackNotFullyAllowed_UsesMaskedPrompt()
    {
        var speechService = CreateStrictSpeechWithConfirmationForwarding();
        var transcripts = CreateSensitiveNameTranscripts();
        SetupValueCapture(speechService, transcripts,
            prompt => prompt.Contains("Endet auf", StringComparison.Ordinal) || prompt.Contains("Name", StringComparison.Ordinal) || prompt.Contains("Alle Felder", StringComparison.Ordinal));
        AllowGermanFeedback(speechService);
        SetupReadbackConsent(speechService, accepted: false);

        var (turn, handler) = CreateSensitiveReadbackTurn(speechService.Object);

        var result = await turn.RunAsync(handler);

        await turn.AssertSubmittedNameAsync(result, "Geheimwert");
    }

    private static Queue<string?> CreateSensitiveNameTranscripts()
        => new(["Geheimwert", "übernehmen"]);

    private static (FormVoiceCommandFieldInteractionTurn Turn, FormVoiceCommandFieldInteractionHandler Handler)
        CreateSensitiveReadbackTurn(IFormVoiceCommandSpeechService speechService)
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Strict);
        var session = CreateTestSession();
        telemetry.Setup(t => t.TrackGlobalCommand(session, "submit"));

        SetupCapturedNameTelemetry(telemetry, session, InputModes.Voice);
        SetupNoCommandResolutionTelemetry(telemetry, session);

        var handler = CreateSubmitFieldInteractionHandler(telemetry.Object, speechService, session);

        var contract = CreateMinimalContract(privacyClass: PrivacyClass.Sensitive);
        var context = CreateContext(contract);
        var turn = new FormVoiceCommandFieldInteractionTurn(context, telemetry.Object, session);
        return (turn, handler);
    }
}
