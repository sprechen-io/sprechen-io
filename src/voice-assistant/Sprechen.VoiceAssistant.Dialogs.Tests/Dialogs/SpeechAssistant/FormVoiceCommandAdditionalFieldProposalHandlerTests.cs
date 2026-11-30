using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.AdditionalFieldProposalTestContract;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.AdditionalFieldProposalTestTurn;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandAdditionalFieldProposalFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft Zustimmung, Ablehnung, ausbleibende Entscheidung und Abbruch.
/// </summary>
[Collection(nameof(FormVoiceCommandAdditionalFieldProposalHandlerTests))]
public sealed class FormVoiceCommandAdditionalFieldProposalHandlerTests
{
    [Fact]
    public async Task ProposeAsync_WhenCandidateAccepted_AppliesValueAndRecordsAccepted()
    {
        var interpreter = new FormInterpreterRuntimeOwner(CreateContract(), "de", ImmutableDictionary<string, string>.Empty);
        var commandTelemetry = new Mock<IEvaluationCommandTelemetry>(MockBehavior.Loose);
        var (handler, speechService, spokenTexts) = CreateHandler(commandTelemetry.Object, "ja");
        var (turnContext, session) = CreateTurnContext(interpreter);

        await handler.ProposeAsync(turnContext, "Stadt: Berlin", CancellationToken.None);

        var values = await interpreter.GetValuesSnapshotAsync();
        Assert.Equal("Berlin", values["city"]);
        Assert.Equal("nameField", (await interpreter.GetFocusedFieldAsync()).FieldId);

        VerifyOutcome(commandTelemetry, session, TelemetryAmbiguityResults.Accepted);
        Assert.Contains(
            FormAdditionalFieldProposalPromptBuilder.GetAppliedPrompt(
                CreateContract(), "de", "Stadt", "Berlin", PolitenessLevel.Formal),
            spokenTexts);
        speechService.Verify(
            s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                "de",
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ProposeAsync_WhenCandidateDeclined_DiscardsValueAndRecordsCorrected()
    {
        var interpreter = new FormInterpreterRuntimeOwner(CreateContract(), "de", ImmutableDictionary<string, string>.Empty);
        var commandTelemetry = new Mock<IEvaluationCommandTelemetry>(MockBehavior.Loose);
        var (handler, _, _) = CreateHandler(commandTelemetry.Object, "nein");
        var (turnContext, session) = CreateTurnContext(interpreter);

        await handler.ProposeAsync(turnContext, "Stadt: Berlin", CancellationToken.None);

        var values = await interpreter.GetValuesSnapshotAsync();
        Assert.False(values.TryGetValue("city", out var cityValue) && cityValue == "Berlin");
        VerifyOutcome(commandTelemetry, session, TelemetryAmbiguityResults.Corrected);
    }

    [Fact]
    public async Task ProposeAsync_WhenNoDecisionIsHeard_ReasksOnceThenSkipsAudibly()
    {
        var contract = CreateContract();
        var interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);
        var commandTelemetry = new Mock<IEvaluationCommandTelemetry>(MockBehavior.Loose);
        var (handler, speechService, spokenTexts) = CreateHandler(commandTelemetry.Object, decisionTranscript: null);
        var (turnContext, session) = CreateTurnContext(interpreter, contract);

        await handler.ProposeAsync(turnContext, "Stadt: Berlin", CancellationToken.None);

        var values = await interpreter.GetValuesSnapshotAsync();
        Assert.False(values.ContainsKey("city"));
        VerifyOutcome(commandTelemetry, session, TelemetryAmbiguityResults.Corrected);
        Assert.Contains(
            FormAdditionalFieldProposalPromptBuilder.GetSkippedPrompt(
                contract, "de", "Stadt", "Berlin", PolitenessLevel.Formal),
            spokenTexts);
        speechService.Verify(
            s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Fact]
    public async Task ProposeAsync_WhenOkayAlexCancelIsHeard_DoesNotApplyAndStopsRemainingCandidates()
    {
        var contract = CreateContract();
        var interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);
        var commandTelemetry = new Mock<IEvaluationCommandTelemetry>(MockBehavior.Loose);
        var (handler, speechService, spokenTexts) = CreateHandler(commandTelemetry.Object, "Okay Alex abbrechen");
        var (turnContext, session) = CreateTurnContext(interpreter, contract);

        await handler.ProposeAsync(turnContext, "Stadt: Berlin; Notiz: Park", CancellationToken.None);

        var values = await interpreter.GetValuesSnapshotAsync();
        Assert.False(values.ContainsKey("city"));
        Assert.False(values.ContainsKey("note"));
        Assert.Equal("nameField", (await interpreter.GetFocusedFieldAsync()).FieldId);
        VerifyOutcome(commandTelemetry, session, TelemetryAmbiguityResults.Corrected);
        Assert.Contains(
            FormAdditionalFieldProposalPromptBuilder.GetSkippedPrompt(
                contract, "de", "Stadt", "Berlin", PolitenessLevel.Formal),
            spokenTexts);
        speechService.Verify(
            s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ProposeAsync_WhenOkayLeadInCancelIsHeard_DoesNotApplyAndStopsRemainingCandidates()
    {
        var contract = CreateContract();
        var interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);
        var commandTelemetry = new Mock<IEvaluationCommandTelemetry>(MockBehavior.Loose);
        var (handler, speechService, spokenTexts) = CreateHandler(commandTelemetry.Object, "Okay abbrechen");
        var (turnContext, session) = CreateTurnContext(interpreter, contract);

        await handler.ProposeAsync(turnContext, "Stadt: Berlin; Notiz: Park", CancellationToken.None);

        var values = await interpreter.GetValuesSnapshotAsync();
        Assert.False(values.ContainsKey("city"));
        Assert.False(values.ContainsKey("note"));
        Assert.Equal("nameField", (await interpreter.GetFocusedFieldAsync()).FieldId);
        VerifyOutcome(commandTelemetry, session, TelemetryAmbiguityResults.Corrected);
        Assert.Contains(
            FormAdditionalFieldProposalPromptBuilder.GetSkippedPrompt(
                contract, "de", "Stadt", "Berlin", PolitenessLevel.Formal),
            spokenTexts);
        speechService.Verify(
            s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
