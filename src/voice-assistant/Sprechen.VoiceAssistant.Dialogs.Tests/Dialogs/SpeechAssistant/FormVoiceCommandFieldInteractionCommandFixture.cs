using Moq;
using Sprechen.Mda.Contracts.V1;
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
            .ReturnsAsync(VoiceCommandDialogResult.Submitted(
                "app",
                "current",
                ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase)));
        return router;
    }

    internal static FormVoiceCommandContext CreateGermanCommandContext(FormContract contract)
    {
        var application = new ApplicationDescriptor
        {
            ApplicationId = "app",
            DisplayName = new LocalizedText { ["de"] = "App" },
            Description = new LocalizedText { ["de"] = "App" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            Forms =
            [
                new FormDescriptor
                {
                    FormId = FormId.From("current"),
                    DisplayName = new LocalizedText { ["de"] = "Teil 1" },
                    Description = new LocalizedText { ["de"] = "Teil 1" },
                    LatestContractVersion = "1",
                    AvailableContractVersions = ["1"]
                }
            ]
        };

        return new FormVoiceCommandContext(
            SessionIdentity: new FormVoiceCommandSessionIdentity(
                IsoCode: "de",
                ApplicationId: "app",
                FormId: "current",
                WakeWordActivationForms: ["okay"]),
            Selection: new FormVoiceCommandSelectionContext(
                VoiceSettings: new VoiceDialogSettings(),
                Application: application,
                CompletedFormIds: ImmutableHashSet.Create<string>(StringComparer.OrdinalIgnoreCase),
                Form: application.Forms[0],
                Contract: contract),
            Values: new FormVoiceCommandValueSnapshot(
                ValuesByVariableId: ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
                SharedAdoptions: []));
    }

    internal static Mock<IFormVoiceCommandGlobalCommandRouter> CreateBackToSelectionRouter(string commandId)
    {
        var expectedResult = CreateBackToSelectionResult();
        var router = CreateSubmitRouter();
        SetupCommand(router, commandId, expectedResult);
        return router;
    }

    internal static VoiceCommandDialogResult CreateBackToSelectionResult()
        => VoiceCommandDialogResult.BackToFormSelection(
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
