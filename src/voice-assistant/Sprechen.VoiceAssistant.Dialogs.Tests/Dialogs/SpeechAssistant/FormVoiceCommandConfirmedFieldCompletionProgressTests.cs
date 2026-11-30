using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.VoiceAssistant.Prompting.Dialogs.SpeechAssistant;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmedFieldCompletionClosingFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmedFieldCompletionFeedbackFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandConfirmedFieldCompletionTurnFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormVoiceCommandConfirmedFieldCompletionTestCollection.Name)]
public sealed class FormVoiceCommandConfirmedFieldCompletionProgressTests
{
    [Fact]
    public async Task AutoAdvanceOn_WhenAnswerableTotalWalksFromSevenToEight_SpeaksChangeAfterCommit_NotASecondCountSentence()
    {
        // Die Feldanzahl wird von sieben auf acht simuliert. Der Abschluss soll
        // die Änderung melden; die nächste Positionsansage gehört zum Feldeinstieg.
        var spoken = new List<string>();
        var speechService = CreateSpeakingSpeechService(text => spoken.Add(text));
        var earconPlayer = CreateEarconPlayer();
        var field = CreateFieldSnapshot();
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        interpreter.Setup(i => i.TryMoveFocusNextAsync()).ReturnsAsync(true);
        interpreter.Setup(i => i.GetFocusedFieldAsync()).ReturnsAsync(field);
        interpreter.Setup(i => i.GetStatusSnapshotAsync()).ReturnsAsync(CreateStatusSnapshot(allTotal: 8, fieldIndex: 8));

        var flow = new FormVoiceCommandConfirmedFieldCompletionFlow(
            speechService.Object,
            earconPlayer.Object,
            CreateNoopClosingFlow());
        var turnContext = CreateTurnContext(new VoiceDialogSettings(), interpreter.Object, field, out var stateTracker);
        stateTracker.RecordFieldEntryAnswerableTotal(7);

        var result = await flow.CompleteAsync(turnContext, CancellationToken.None);

        Assert.True(result.ShouldContinue);
        Assert.Equal(
            [
                FormDialogFlowPromptTextResolver.GetCommitAcceptedPrompt("de"),
                FormDialogFlowPromptTextResolver.GetProgressAnswerableTotalChangedPrompt("de", 7, 8)
            ],
            spoken);
        Assert.DoesNotContain("Eingabefelder abgeschlossen", string.Join(" ", spoken), StringComparison.Ordinal);
        Assert.DoesNotContain("Feld 8 von 8", string.Join(" ", spoken), StringComparison.Ordinal);
        interpreter.Verify(i => i.GetStatusSnapshotAsync(), Times.Once);
    }

    [Fact]
    public async Task AutoAdvanceOn_WhenAnswerableTotalWalksFromEightToSeven_WithoutNextField_SpeaksChangeWithBothNumbers()
    {
        var (closingFlow, _, router, earconPlayer) = CreateClosingFlow("absenden");
        router
            .Setup(r => r.TryHandleAsync(
                It.Is<CommandId>(c => c.Value == "submit"),
                It.IsAny<FormVoiceCommandGlobalCommandContext>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(VoiceCommandDialogResult.Submitted(
                "app",
                "current",
                ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase)));

        var spoken = new List<string>();
        var completionSpeech = CreateSpeakingSpeechService(text => spoken.Add(text));
        var field = CreateFieldSnapshot();
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        interpreter.Setup(i => i.TryMoveFocusNextAsync()).ReturnsAsync(false);
        interpreter.Setup(i => i.GetFocusedFieldIdAsync()).ReturnsAsync(field.FieldId);
        interpreter.Setup(i => i.GetFocusedFieldAsync()).ReturnsAsync(field);
        interpreter.Setup(i => i.GetStatusSnapshotAsync()).ReturnsAsync(CreateStatusSnapshot(allTotal: 7, fieldIndex: 7));

        var flow = new FormVoiceCommandConfirmedFieldCompletionFlow(
            completionSpeech.Object,
            earconPlayer.Object,
            closingFlow);
        var turnContext = CreateTurnContext(new VoiceDialogSettings(), interpreter.Object, field, out var stateTracker);
        stateTracker.RecordFieldEntryAnswerableTotal(8);

        await flow.CompleteAsync(turnContext, CancellationToken.None);

        Assert.Equal(
            [FormDialogFlowPromptTextResolver.GetProgressAnswerableTotalChangedPrompt("de", 8, 7)],
            spoken);
    }

    [Fact]
    public async Task AutoAdvanceOn_WhenAnswerableTotalStays_DoesNotSpeakAChange()
    {
        var spoken = new List<string>();
        var speechService = CreateSpeakingSpeechService(text => spoken.Add(text));
        var earconPlayer = CreateEarconPlayer();
        var field = CreateFieldSnapshot();
        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        interpreter.Setup(i => i.TryMoveFocusNextAsync()).ReturnsAsync(true);
        interpreter.Setup(i => i.GetFocusedFieldAsync()).ReturnsAsync(field);
        interpreter.Setup(i => i.GetStatusSnapshotAsync()).ReturnsAsync(CreateStatusSnapshot(allTotal: 7, fieldIndex: 3));

        var flow = new FormVoiceCommandConfirmedFieldCompletionFlow(
            speechService.Object,
            earconPlayer.Object,
            CreateNoopClosingFlow());
        var turnContext = CreateTurnContext(new VoiceDialogSettings(), interpreter.Object, field, out var stateTracker);
        stateTracker.RecordFieldEntryAnswerableTotal(7);

        await flow.CompleteAsync(turnContext, CancellationToken.None);

        Assert.Equal([FormDialogFlowPromptTextResolver.GetCommitAcceptedPrompt("de")], spoken);
    }

    private static FormStatusSnapshot CreateStatusSnapshot(int allTotal, int fieldIndex)
        => new(
            Navigation: new FormStatusNavigationPosition(
                CurrentFormId: null,
                CurrentFormIndex: null,
                TotalForms: null,
                CurrentFieldGroupId: "main",
                CurrentFieldGroupIndex: 1,
                TotalFieldGroups: 8,
                CurrentFieldId: "name"),
            Progress: new FormStatusCompletionProgress(
                AllFields: new FormStatusProgressDimension(0, allTotal),
                RequiredFieldsOnly: new FormStatusProgressDimension(0, 0),
                FieldGroupBased: new FormStatusProgressDimension(0, 0)),
            CurrentFieldLabel: "Name",
            CurrentFieldIndex: fieldIndex,
            CurrentFieldGroupTitle: "Main",
            OpenRequiredFieldCount: 0,
            ValidationErrorCount: 0);
}
