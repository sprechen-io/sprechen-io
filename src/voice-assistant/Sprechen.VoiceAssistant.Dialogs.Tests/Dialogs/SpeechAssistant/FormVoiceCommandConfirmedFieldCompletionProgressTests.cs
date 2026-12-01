using Moq;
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
        var (flow, turnContext, interpreter, spoken) =
            CreateAdvancingTurnWithProgress(previousTotal: 7, allTotal: 8, fieldIndex: 8);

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
        var (closingFlow, _, _, earconPlayer) = CreateExplicitSubmitClosingFlow();

        var spoken = new List<string>();
        var completionSpeech = CreateSpeakingSpeechService(text => spoken.Add(text));
        var field = CreateFieldSnapshot();
        var interpreter = CreateLastFieldInterpreter(field);
        interpreter.Setup(i => i.GetStatusSnapshotAsync()).ReturnsAsync(CreateStatusSnapshot(allTotal: 7, fieldIndex: 7));

        var (flow, turnContext, stateTracker) = CreateCompletionTurn(
            completionSpeech, earconPlayer, interpreter, field, closingFlow: closingFlow);
        stateTracker.RecordFieldEntryAnswerableTotal(8);

        await flow.CompleteAsync(turnContext, CancellationToken.None);

        Assert.Equal(
            [FormDialogFlowPromptTextResolver.GetProgressAnswerableTotalChangedPrompt("de", 8, 7)],
            spoken);
    }

    [Fact]
    public async Task AutoAdvanceOn_WhenAnswerableTotalStays_DoesNotSpeakAChange()
    {
        var (flow, turnContext, _, spoken) =
            CreateAdvancingTurnWithProgress(previousTotal: 7, allTotal: 7, fieldIndex: 3);

        await flow.CompleteAsync(turnContext, CancellationToken.None);

        Assert.Equal([FormDialogFlowPromptTextResolver.GetCommitAcceptedPrompt("de")], spoken);
    }

    private static (
        FormVoiceCommandConfirmedFieldCompletionFlow Flow,
        FormVoiceCommandFieldTurnContext Context,
        Mock<IFormDialogRuntime> Interpreter,
        List<string> Spoken) CreateAdvancingTurnWithProgress(int previousTotal, int allTotal, int fieldIndex)
    {
        var spoken = new List<string>();
        var speechService = CreateSpeakingSpeechService(text => spoken.Add(text));
        var earconPlayer = CreateEarconPlayer();
        var field = CreateFieldSnapshot();
        var interpreter = CreateAdvancingInterpreter(field);
        interpreter.Setup(i => i.GetStatusSnapshotAsync()).ReturnsAsync(CreateStatusSnapshot(allTotal, fieldIndex));

        var (flow, context, stateTracker) = CreateCompletionTurn(speechService, earconPlayer, interpreter, field);
        stateTracker.RecordFieldEntryAnswerableTotal(previousTotal);
        return (flow, context, interpreter, spoken);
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
