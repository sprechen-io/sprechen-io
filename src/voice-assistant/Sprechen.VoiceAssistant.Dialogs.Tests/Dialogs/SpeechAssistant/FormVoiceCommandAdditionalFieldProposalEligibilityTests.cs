using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.AdditionalFieldProposalTestContract;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.AdditionalFieldProposalTestTurn;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandAdditionalFieldProposalFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft, ob ein zusätzliches Feld vorgeschlagen und sein Wert vorgelesen werden darf.
/// </summary>
[Collection(nameof(FormVoiceCommandAdditionalFieldProposalHandlerTests))]
public sealed class FormVoiceCommandAdditionalFieldProposalEligibilityTests
{
    [Fact]
    public async Task ProposeAsync_WhenTargetIsProtectedAndUnavailable_NeverSpeaksTheHeardValue()
    {
        var contract = CreateContract(cityEditability: FieldEditability.ReadOnly, protectCityReadback: true);
        var interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);
        var commandTelemetry = new Mock<IEvaluationCommandTelemetry>(MockBehavior.Loose);
        var (handler, _, spokenTexts) = CreateHandler(commandTelemetry.Object, "ja");
        var (turnContext, session) = CreateTurnContext(interpreter, contract);

        await handler.ProposeAsync(turnContext, "Stadt: Berlin", CancellationToken.None);

        Assert.NotEmpty(spokenTexts);
        Assert.All(spokenTexts, text => Assert.DoesNotContain("Berlin", text, StringComparison.Ordinal));
        VerifyOutcome(commandTelemetry, session, TelemetryAmbiguityResults.Corrected);
    }

    [Fact]
    public async Task ProposeAsync_WhenTargetIsDeclaredReadOnly_DoesNotOfferAndRecordsCorrected()
    {
        var contract = CreateContract(cityEditability: FieldEditability.ReadOnly);
        IFormDialogRuntime interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);
        var commandTelemetry = new Mock<IEvaluationCommandTelemetry>(MockBehavior.Loose);
        var (handler, speechService, spokenTexts) = CreateHandler(commandTelemetry.Object, "ja");
        var (turnContext, session) = CreateTurnContext(interpreter, contract);

        await handler.ProposeAsync(turnContext, "Stadt: Berlin", CancellationToken.None);

        var values = await interpreter.GetValuesSnapshotAsync();
        Assert.False(values.ContainsKey("city"));
        VerifyOutcome(commandTelemetry, session, TelemetryAmbiguityResults.Corrected);
        Assert.Contains(
            FormAdditionalFieldProposalPromptBuilder.GetUnavailablePrompt(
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
            Times.Never);
    }

    [Fact]
    public async Task ProposeAsync_WhenNoExtraFieldMention_IsNoOpWithoutProposalOrTelemetry()
    {
        var interpreter = new FormInterpreterRuntimeOwner(CreateContract(), "de", ImmutableDictionary<string, string>.Empty);
        var commandTelemetry = new Mock<IEvaluationCommandTelemetry>(MockBehavior.Strict);
        var (handler, speechService, _) = CreateHandler(commandTelemetry.Object, "ja");
        var (turnContext, _) = CreateTurnContext(interpreter);

        await handler.ProposeAsync(turnContext, "Max Mustermann", CancellationToken.None);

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
            Times.Never);
        commandTelemetry.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ProposeAsync_WhenFocusedValueContainsLabelLikeWord_IsNoOp()
    {
        IFormDialogRuntime interpreter = new FormInterpreterRuntimeOwner(CreateContract(), "de", ImmutableDictionary<string, string>.Empty);
        Assert.True(await interpreter.TrySetFocusToFieldIdAsync("noteField"));
        var commandTelemetry = new Mock<IEvaluationCommandTelemetry>(MockBehavior.Strict);
        var (handler, speechService, _) = CreateHandler(commandTelemetry.Object, "ja");
        var (turnContext, _) = CreateTurnContext(interpreter, focusedFieldId: "noteField");

        await handler.ProposeAsync(turnContext, "Stadt Park ist schoen", CancellationToken.None);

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
            Times.Never);
        commandTelemetry.VerifyNoOtherCalls();
    }
}
