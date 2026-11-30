using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.ParsedCommandBranchTestFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionSpeechFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormVoiceCommandFieldTranscriptBranchTestCollection.Name)]
public sealed class FormVoiceCommandAmbiguityTranscriptBranchTests
{
    [Fact]
    public async Task ResolveAsync_WhenNoAmbiguity_ReturnsDefaultAcceptedTelemetry()
    {
        var telemetry = new Mock<IEvaluationTelemetry>(MockBehavior.Loose);
        var speechService = CreateStrictSpeechWithConfirmationForwarding();
        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        var errorHandling = new FormVoiceCommandFieldErrorHandlingService(
            telemetry.Object, speechService.Object, new FormVoiceCommandSpokenOutputReplayBuffer(), new CaptureReplayPolicy());
        var owner = new FormVoiceCommandAmbiguityTranscriptBranch(
            new FormVoiceCommandAmbiguityResolver(),
            errorHandling,
            new FormVoiceCommandInputVsCommandTelemetry(
                telemetry.Object,
                new InputVsCommandResolutionStrategyMapper()));
        var turnContext = FormVoiceCommandFieldTranscriptBranchTestTurn.CreateForInterpretation(telemetry.Object);

        var result = await owner.ResolveAsync(
            turnContext,
            CreateNoCommandInterpretation("max mustermann", hasExplicitCommandPrefix: false),
            sttConfidencePercent: 87,
            CancellationToken.None);

        Assert.False(result.HasFinalResult);
        Assert.Equal("max mustermann", result.RequiredTranscriptForApply);
        Assert.Equal(87, result.SttConfidencePercent);
        Assert.NotNull(result.AmbiguityTelemetry);
        Assert.Equal("input_vs_command", result.AmbiguityTelemetry.Value.AmbiguityType);
        Assert.Equal("context_default", result.AmbiguityTelemetry.Value.ResolutionStrategy);
        Assert.Equal(CommandSignalClass.NoCommand, result.AmbiguityTelemetry.Value.CommandSignalClass);
        Assert.Equal("accepted", result.AmbiguityTelemetry.Value.Result);
        Assert.Null(result.AmbiguityTelemetry.Value.CommandId);
        router.VerifyNoOtherCalls();
        speechService.VerifyNoOtherCalls();
    }
}
