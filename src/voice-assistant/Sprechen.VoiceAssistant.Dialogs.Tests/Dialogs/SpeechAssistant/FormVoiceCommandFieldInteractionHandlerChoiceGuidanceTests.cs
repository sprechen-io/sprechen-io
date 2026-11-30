using Moq;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionEntryPromptFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldInteractionHandlerTests))]
public sealed class FormVoiceCommandFieldInteractionHandlerChoiceGuidanceTests
{
    [Theory]
    [InlineData("enum", false)]
    [InlineData("enum", true)]
    [InlineData("set", false)]
    [InlineData("set", true)]
    public async Task HandleAsync_FirstChoiceTurn_PutsExistingGuidanceAfterOptions(string valueKind, bool allowBargeIn)
    {
        const string options = "Zur Auswahl stehen Marta und Lea.";
        const string guidance = "Zur Information. Vorname. Der vorgegebene Wert lautet: Marta. ist Marta";
        var contract = CreateGuidedNamePairContract();
        contract.Variables.Single(v => v.VariableId.Value == "name").ValueType = JsonDocument.Parse(
            $$$"""{"kind":"{{{valueKind}}}","values":[{"code":"marta","displayName":{"de":"Marta"}},{"code":"lea","displayName":{"de":"Lea"}}]}""").RootElement;
        contract.Fields.Single(f => f.FieldId.Value == "nameField").HelpText = new LocalizedText { ["de"] = options };
        var session = new EvaluationSession("choice-guidance", EvaluationChannel.Voice, "app", "current");
        var stateTracker = new FormVoiceCommandStateTracker(Mock.Of<IEvaluationTelemetry>(), session);

        var prompt = await EnterFieldAndCaptureEntryPromptAsync(
            contract, 0, session, stateTracker, allowBargeIn: allowBargeIn);

        Assert.EndsWith(guidance, prompt, StringComparison.Ordinal);
        Assert.Equal(1, prompt.Split(options, StringSplitOptions.None).Length - 1);
        Assert.Equal(1, prompt.Split(guidance, StringSplitOptions.None).Length - 1);
        Assert.True(prompt.IndexOf(options, StringComparison.Ordinal) < prompt.IndexOf(guidance, StringComparison.Ordinal));
        if (valueKind == "set")
        {
            Assert.Contains(SetStructureHintMarker, prompt, StringComparison.Ordinal);
            Assert.True(prompt.IndexOf(SetStructureHintMarker, StringComparison.Ordinal) < prompt.IndexOf(guidance, StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task HandleAsync_GroupChangesAndReturnVisit_AnnounceEachGuidanceOnce()
    {
        var contract = CreateTwoGuidedGroupsContract();
        var session = new EvaluationSession("group-guidance", EvaluationChannel.Voice, "app", "current");
        var stateTracker = new FormVoiceCommandStateTracker(Mock.Of<IEvaluationTelemetry>(), session);

        var first = await EnterFieldAndCaptureEntryPromptAsync(contract, 0, session, stateTracker);
        var sameGroup = await EnterFieldAndCaptureEntryPromptAsync(contract, 0, session, stateTracker);
        var nextGroup = await EnterFieldAndCaptureEntryPromptAsync(contract, 1, session, stateTracker);
        var returned = await EnterFieldAndCaptureEntryPromptAsync(contract, 0, session, stateTracker);

        Assert.Contains("Zur Information.", first, StringComparison.Ordinal);
        Assert.DoesNotContain("Zur Information.", sameGroup, StringComparison.Ordinal);
        Assert.EndsWith("Zur Information. Zweiter Hinweis ist Lea", nextGroup, StringComparison.Ordinal);
        Assert.DoesNotContain("Zur Information.", returned, StringComparison.Ordinal);
    }
}
