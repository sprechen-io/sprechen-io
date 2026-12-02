using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;
using System.Collections.Immutable;
using System.Linq.Expressions;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldInteractionCommandFixture
{
    internal static Mock<IFormVoiceCommandSubmissionService> CreateBlockedSubmissionService(EvaluationSession session)
    {
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        submissionService
            .Setup(s => s.TrySubmitAsync(
                It.IsAny<IFormDialogRuntime>(),
                It.IsAny<FormContract>(),
                session,
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<IFormVoiceCommandDialogStateTracker>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(FormSubmissionResult.BlockedAwaitingCorrection);
        return submissionService;
    }

    internal static Mock<IFormVoiceCommandGlobalCommandRouter> CreateSubmitRouter()
    {
        var router = new Mock<IFormVoiceCommandGlobalCommandRouter>(MockBehavior.Strict);
        router
            .Setup(r => r.TryHandleAsync(
                It.Is<CommandId>(c => c.Value == "submit"),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(VoiceCommandLifecycleResults.Submitted(
                "app",
                "current",
                ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase)));
        return router;
    }

    internal static FormVoiceCommandContext CreateGermanCommandContext(FormContract contract)
    {
        var form = FormVoiceCommandContextFixture.CreateGermanForm("current", "Teil 1");
        var application = FormVoiceCommandContextFixture.CreateGermanApplication("app", "App", form);
        var identity = new FormVoiceCommandSessionIdentity(
            IsoCode: "de",
            ApplicationId: "app",
            FormId: "current",
            WakeWordActivationForms: ["okay"]);

        return FormVoiceCommandContextFixture.CreateEmptyContext(
            identity, new VoiceDialogSettings(), application, form, contract);
    }

    internal static Mock<IFormVoiceCommandGlobalCommandRouter> CreateBackToSelectionRouter(string commandId)
    {
        var expectedResult = CreateBackToSelectionResult();
        var router = CreateSubmitRouter();
        SetupCommand(router, commandId, expectedResult);
        return router;
    }

    internal static void AssertBackToFormSelection(FormVoiceCommandFieldHandlingResult result)
    {
        Assert.NotNull(result.DialogResult);
        Assert.Equal(VoiceCommandNavigationKind.BackToFormSelection, result.DialogResult.Navigation);
    }

    internal static VoiceCommandDialogResult CreateBackToSelectionResult()
        => VoiceCommandNavigationResults.BackToFormSelection(
            "app",
            "current",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));

    internal static void SetupCommand(
        Mock<IFormVoiceCommandGlobalCommandRouter> router,
        string commandId,
        VoiceCommandDialogResult? result)
        => router.Setup(RoutedCommand(commandId)).ReturnsAsync(result);

    internal static Expression<Func<IFormVoiceCommandGlobalCommandRouter, Task<VoiceCommandDialogResult?>>> RoutedCommand(
        string commandId)
        => r => r.TryHandleAsync(
            CommandId.From(commandId),
            It.IsAny<FormVoiceCommandGlobalCommandContext>(),
            It.IsAny<CancellationToken>());
}
