using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormClosingReviewCommands
{
    private readonly Mock<IEvaluationCommandTelemetry> _commandTelemetry = new(MockBehavior.Loose);

    public Mock<IFormVoiceCommandGlobalCommandRouter> Router { get; } = new(MockBehavior.Loose);

    public FormVoiceCommandGlobalCommandExecutionService CreateExecutionService()
        => new(_commandTelemetry.Object, Router.Object);

    public void RouteSubmitAsSubmitted()
        => Router
            .Setup(r => r.TryHandleAsync(
                It.Is<CommandId>(c => c.Value == "submit"),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(VoiceCommandLifecycleResults.Submitted(
                "app",
                "current",
                ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase)));

    public void RouteAsContinue(string commandId)
        => Router
            .Setup(r => r.TryHandleAsync(
                It.Is<CommandId>(c => c.Value == commandId),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((VoiceCommandDialogResult?)null);

    public void VerifySubmitRouted(Times times)
        => VerifyCommandRouted("submit", times);

    public void VerifyNoCommandRoutedOtherThan(string commandId)
        => Router.Verify(
            r => r.TryHandleAsync(It.Is<CommandId>(c => c.Value != commandId), It.IsAny<FormVoiceCommandGlobalCommandContext>(), It.IsAny<CancellationToken>()),
            Times.Never);

    public void VerifyCommandRouted(string commandId, Times times)
        => Router.Verify(
            r => r.TryHandleAsync(It.Is<CommandId>(c => c.Value == commandId), It.IsAny<FormVoiceCommandGlobalCommandContext>(), It.IsAny<CancellationToken>()),
            times);

    public void VerifyCommandRecognized(EvaluationSession session, string commandId, Times times)
        => _commandTelemetry.Verify(
            t => t.TrackGlobalCommand(session, commandId),
            times);
}
