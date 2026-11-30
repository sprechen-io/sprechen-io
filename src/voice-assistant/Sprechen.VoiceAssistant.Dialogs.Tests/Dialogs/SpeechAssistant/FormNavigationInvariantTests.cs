using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Hält die Navigationsregeln fest, die das Navigationsmodell als feste Regeln des Interpreters
/// beschreibt: „weiter“ auf dem letzten Feld ist ein Absendeversuch, und trifft eine
/// Sprungäußerung mehrere Stufen zugleich, gewinnt die höhere Stufe.
/// </summary>
public sealed class FormNavigationInvariantTests
{
    [Fact]
    public async Task Next_WhenNoFieldFollows_AttemptsSubmissionOnce()
    {
        var submission = CreateSubmission();
        var interpreter = new Mock<IFormDialogRuntime>();
        interpreter.Setup(i => i.TryMoveFocusNextAsync()).ReturnsAsync(false);

        var handler = new FormVoiceCommandNavigationHandler(
            Mock.Of<IEvaluationFormTelemetry>(),
            submission.Object,
            Mock.Of<IFormVoiceCommandSpeechService>());
        await handler.HandleAsync(FormNavigationNextContext.Create(interpreter.Object), CancellationToken.None);

        submission.Verify(
            s => s.TrySubmitAsync(
                interpreter.Object,
                It.IsAny<FormContract>(),
                It.IsAny<EvaluationSession>(),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<IFormVoiceCommandDialogStateTracker>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Next_WhenAFieldFollows_MovesWithoutSubmitting()
    {
        var submission = CreateSubmission();
        var interpreter = new Mock<IFormDialogRuntime>();
        interpreter.Setup(i => i.TryMoveFocusNextAsync()).ReturnsAsync(true);

        var handler = new FormVoiceCommandNavigationHandler(
            Mock.Of<IEvaluationFormTelemetry>(),
            submission.Object,
            Mock.Of<IFormVoiceCommandSpeechService>());
        await handler.HandleAsync(FormNavigationNextContext.Create(interpreter.Object), CancellationToken.None);

        submission.VerifyNoOtherCalls();
    }

    [Fact]
    public void Jump_WhenSpokenNameAndLabelCollide_SpokenNameWinsEvenAgainstDocumentOrder()
    {
        var resolver = FormNavigationCollisionFixture.CreateResolver();

        Assert.True(resolver.TryResolve(FormJumpTarget.From("kontakt"), out var target));

        Assert.Equal(FormJumpTargetKind.Field, target!.Kind);
        Assert.Equal("mailField", target.TargetId);
    }

    [Fact]
    public void Jump_WhenLabelAndFieldGroupTitleCollide_FieldLabelWins()
    {
        var resolver = FormNavigationCollisionFixture.CreateResolver();

        Assert.True(resolver.TryResolve(FormJumpTarget.From("adresse"), out var target));

        Assert.Equal(FormJumpTargetKind.Field, target!.Kind);
        Assert.Equal("cityField", target.TargetId);
    }

    [Fact]
    public void Jump_WhenFieldGroupTitleAndSynonymCollide_FieldGroupTitleWins()
    {
        var resolver = FormNavigationCollisionFixture.CreateResolver();

        Assert.True(resolver.TryResolve(FormJumpTarget.From("einstieg"), out var target));

        Assert.Equal(FormJumpTargetKind.FieldGroup, target!.Kind);
        Assert.Equal("entry", target.TargetId);
    }

    private static Mock<IFormVoiceCommandSubmissionService> CreateSubmission()
    {
        var submission = new Mock<IFormVoiceCommandSubmissionService>();
        submission
            .Setup(s => s.TrySubmitAsync(
                It.IsAny<IFormDialogRuntime>(),
                It.IsAny<FormContract>(),
                It.IsAny<EvaluationSession>(),
                It.IsAny<string>(),
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<IFormVoiceCommandDialogStateTracker>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(FormSubmissionResult.BlockedAwaitingCorrection);
        return submission;
    }
}
