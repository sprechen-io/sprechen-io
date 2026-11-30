using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Speech.TestDoubles;
using Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmedFieldCompletionClosingFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmedFieldCompletionFeedbackFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmedFieldCompletionTurnFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormVoiceCommandConfirmedFieldCompletionTestCollection.Name)]
public sealed class FormVoiceCommandConfirmedFieldCompletionNavigationTests
{
    [Fact]
    public async Task AutoAdvance_PlaysNoStructureEarcon()
    {
        // Automatisches Weiterrücken darf weder einen Strukturwechselton
        // noch einen Gruppengrenzton anfordern.

        // Wechsel innerhalb derselben Feldgruppe.
        {
            var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
            var speechService = CreateSpeakingSpeechService(_ => { });
            var earconPlayer = CreateEarconPlayer();

            var currentField = CreateFieldSnapshot();
            var nextSameGroupField = CreateFieldSnapshot();
            var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
            interpreter.Setup(i => i.TryMoveFocusNextAsync()).ReturnsAsync(true);
            interpreter.Setup(i => i.GetFocusedFieldAsync()).ReturnsAsync(nextSameGroupField);

            var flow = new FormVoiceCommandConfirmedFieldCompletionFlow(
                speechService.Object,
                earconPlayer.Object,
                CreateNoopClosingFlow());
            var turnContext = CreateTurnContext(new VoiceDialogSettings(), interpreter.Object, currentField, out _);

            await flow.CompleteAsync(turnContext, CancellationToken.None);

            earconPlayer.Verify(e => e.PlayAsync(EarconId.StructureStepTransition, It.IsAny<CancellationToken>()), Times.Never);
            earconPlayer.Verify(e => e.PlayAsync(EarconId.StructureBoundary, It.IsAny<CancellationToken>()), Times.Never);
        }

        // Wechsel in eine andere Feldgruppe.
        {
            var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
            var speechService = CreateSpeakingSpeechService(_ => { });
            var earconPlayer = CreateEarconPlayer();

            var currentField = CreateFieldSnapshot();
            var nextOtherGroupField = CreateFieldSnapshot(fieldGroupId: "contact");
            var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
            interpreter.Setup(i => i.TryMoveFocusNextAsync()).ReturnsAsync(true);
            interpreter.Setup(i => i.GetFocusedFieldAsync()).ReturnsAsync(nextOtherGroupField);

            var flow = new FormVoiceCommandConfirmedFieldCompletionFlow(
                speechService.Object,
                earconPlayer.Object,
                CreateNoopClosingFlow());
            var turnContext = CreateTurnContext(new VoiceDialogSettings(), interpreter.Object, currentField, out _);

            await flow.CompleteAsync(turnContext, CancellationToken.None);

            earconPlayer.Verify(e => e.PlayAsync(EarconId.StructureBoundary, It.IsAny<CancellationToken>()), Times.Never);
            earconPlayer.Verify(e => e.PlayAsync(EarconId.StructureStepTransition, It.IsAny<CancellationToken>()), Times.Never);
        }
    }

    [Fact]
    public async Task AutoAdvanceOff_SpeaksManualContinuationOnly_NoCommitAck_NoChime()
    {
        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        string? spokenText = null;
        var speechService = CreateSpeakingSpeechService(text => spokenText = text);
        var earconPlayer = new Mock<IEarconPlayer>(MockBehavior.Strict);

        var field = CreateFieldSnapshot();
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);

        var flow = new FormVoiceCommandConfirmedFieldCompletionFlow(
                speechService.Object,
                earconPlayer.Object,
                CreateNoopClosingFlow());
        var turnContext = CreateTurnContext(
            new VoiceDialogSettings { AutoAdvanceAfterCommit = false },
            interpreter.Object,
            field,
            out _);

        var result = await flow.CompleteAsync(turnContext, CancellationToken.None);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        interpreter.Verify(i => i.TryMoveFocusNextAsync(), Times.Never);
        submissionService.VerifyNoOtherCalls();
        speechService.Verify(
            s => s.SpeakSafeAsync(It.IsAny<string>(), "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()),
            Times.Once);
        Assert.Equal(FormDialogFlowPromptTextResolver.GetAutoAdvanceManualContinuationPrompt("de"), spokenText);
        Assert.NotEqual(FormDialogFlowPromptTextResolver.GetCommitAcceptedPrompt("de"), spokenText);
        earconPlayer.Verify(e => e.PlayAsync(It.IsAny<EarconId>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task LoadedDeviceOverride_WhenAutoAdvanceOff_FlowDoesNotAutoAdvance()
    {
        // Nur der simulierte Einstellungsspeicher liefert die geräteweite
        // Abschaltung; im Katalog bleibt automatisches Weiterrücken ungesetzt.
        // Die geladenen Einstellungen müssen diese Vorgabe übernehmen.
        var overrideStore = new Mock<IVoiceDialogSettingsOverrideStore>(MockBehavior.Loose);
        overrideStore
            .Setup(s => s.GetApplicationAllowBargeInOverrideAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((bool?)null);
        overrideStore
            .Setup(s => s.GetDeviceAllowBargeInOverrideAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((bool?)null);
        overrideStore
            .Setup(s => s.GetApplicationAutoAdvanceAfterCommitOverrideAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((bool?)null);
        overrideStore
            .Setup(s => s.GetDeviceAutoAdvanceAfterCommitOverrideAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((bool?)false);

        var loader = new FormVoiceCommandCatalogSnapshotLoader(
            new FixedFormsCatalogDataClient(CreateCatalog()),
            overrideStore.Object,
            NullLogger<FormVoiceCommandCatalogSnapshotLoader>.Instance);

        var snapshot = await loader.LoadAsync("app", "current", CancellationToken.None);

        Assert.NotNull(snapshot);
        Assert.False(snapshot!.BaseVoiceSettings.GetAutoAdvanceAfterCommit());

        var submissionService = new Mock<IFormVoiceCommandSubmissionService>(MockBehavior.Strict);
        var speechService = CreateSpeakingSpeechService(_ => { });
        var earconPlayer = new Mock<IEarconPlayer>(MockBehavior.Strict);

        var field = CreateFieldSnapshot();
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        var flow = new FormVoiceCommandConfirmedFieldCompletionFlow(
                speechService.Object,
                earconPlayer.Object,
                CreateNoopClosingFlow());
        var turnContext = CreateTurnContext(snapshot.BaseVoiceSettings, interpreter.Object, field, out _);

        var result = await flow.CompleteAsync(turnContext, CancellationToken.None);

        Assert.True(result.ShouldContinue);
        Assert.False(result.WasSubmitted);
        interpreter.Verify(i => i.TryMoveFocusNextAsync(), Times.Never);
        speechService.Verify(
            s => s.SpeakSafeAsync(It.IsAny<string>(), "de", It.IsAny<VoiceDialogSettings>(), It.IsAny<CancellationToken>()),
            Times.Once);
        earconPlayer.Verify(e => e.PlayAsync(It.IsAny<EarconId>(), It.IsAny<CancellationToken>()), Times.Never);
        submissionService.VerifyNoOtherCalls();
    }

    private static FormsCatalog CreateCatalog()
    {
        var form = new FormDescriptor
        {
            FormId = FormId.From("current"),
            DisplayName = new LocalizedText { ["de"] = "Teil 1" },
            Description = new LocalizedText { ["de"] = "Teil 1" },
            LatestContractVersion = "1",
            AvailableContractVersions = ["1"]
        };

        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            Applications =
            [
                new ApplicationDescriptor
                {
                    ApplicationId = "app",
                    DisplayName = new LocalizedText { ["de"] = "App" },
                    Description = new LocalizedText { ["de"] = "App" },
                    SupportedLanguages = ["de"],
                    DefaultLanguage = "de",
                    Forms = [form]
                }
            ]
        };
    }
}
