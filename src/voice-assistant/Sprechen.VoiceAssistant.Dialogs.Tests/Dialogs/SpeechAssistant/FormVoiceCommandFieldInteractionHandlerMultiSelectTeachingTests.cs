using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionEntryPromptFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldInteractionHandlerTests))]
public sealed class FormVoiceCommandFieldInteractionHandlerMultiSelectTeachingTests
{
    private const string SetSelectionCountMarker = "2 bis 4 Optionen";

    // Kennzeichnet das Angebot, die aktuelle Auswahl zu übernehmen.
    private const string SetExitCueMarker = "Übernehmen";

    [Fact]
    public async Task HandleAsync_FirstMultiSelectFieldInSession_TeachesAccumulationStructureAtEntry()
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateSetContract(("colors", IsSet: true));

        var entryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);

        Assert.Contains(SetStructureHintMarker, entryPrompt, StringComparison.Ordinal);
        Assert.Contains(SetSelectionCountMarker, entryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_LaterMultiSelectFieldInSameSession_SpeaksOnlySelectionCountWithoutStructureTeaching()
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateSetContract(("colors", IsSet: true), ("toppings", IsSet: true));

        var firstEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);
        var laterEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 1, session, stateTracker);

        Assert.Contains(SetStructureHintMarker, firstEntryPrompt, StringComparison.Ordinal);

        Assert.DoesNotContain(SetStructureHintMarker, laterEntryPrompt, StringComparison.Ordinal);
        Assert.Contains(SetSelectionCountMarker, laterEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_ReEnteringTheSameMultiSelectField_DoesNotRepeatTheStructureTeaching()
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateSetContract(("colors", IsSet: true));

        var firstEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);
        var reEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);

        Assert.Contains(SetStructureHintMarker, firstEntryPrompt, StringComparison.Ordinal);

        Assert.DoesNotContain(SetStructureHintMarker, reEntryPrompt, StringComparison.Ordinal);
        Assert.Contains(SetSelectionCountMarker, reEntryPrompt, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public async Task HandleAsync_MultiSelectRecognitionFailureReprompt_ReTeachesStructureAndThenClearsTheMarker(string isoCode)
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateSetContract(("colors", IsSet: true));
        var structuralHint = FormSetWorkflowPromptBuilder.GetSetAccumulationStructurePrompt(
            contract,
            isoCode,
            new VoiceDialogSettings().GetPolitenessLevel());

        var firstEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker, isoCode);
        var normalReEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker, isoCode);
        stateTracker.ArmStructuralTeachingReteach("colors");
        var failureReprompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker, isoCode);
        var afterFailurePrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker, isoCode);

        Assert.Contains(structuralHint, firstEntryPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain(structuralHint, normalReEntryPrompt, StringComparison.Ordinal);
        Assert.Contains(structuralHint, failureReprompt, StringComparison.Ordinal);
        Assert.DoesNotContain(structuralHint, afterFailurePrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_NonMultiSelectField_NeverTeachesSetStructure_AndDoesNotConsumeTheLatch()
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateSetContract(("name", IsSet: false), ("colors", IsSet: true));

        var nonSetEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);
        var setEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 1, session, stateTracker);

        Assert.DoesNotContain(SetStructureHintMarker, nonSetEntryPrompt, StringComparison.Ordinal);

        Assert.Contains(SetStructureHintMarker, setEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_NewSession_ReArmsSetAccumulationTeaching()
    {
        // Ein neuer Zustandstracker erlaubt die Einführung auch in der zweiten Sitzung.
        var contract = CreateSetContract(("colors", IsSet: true));

        var firstSession = new EvaluationSession("session-1", EvaluationChannel.Voice, "test-app", "form-1");
        var firstTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, firstSession);
        var firstSessionPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, firstSession, firstTracker);

        var secondSession = new EvaluationSession("session-2", EvaluationChannel.Voice, "test-app", "form-1");
        var secondTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, secondSession);
        var secondSessionPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, secondSession, secondTracker);

        Assert.Contains(SetStructureHintMarker, firstSessionPrompt, StringComparison.Ordinal);
        Assert.Contains(SetStructureHintMarker, secondSessionPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public void SetPerTurnPrompt_KeepsTheExitAffordance_AndIsNotTheStructureTeaching()
    {
        // Der Bestätigungstext für die laufende Auswahl enthält das Übernahmeangebot ohne die Einführung zur Mehrfachauswahl.
        var contract = CreateMinimalContract();
        var perTurnPrompt = FormSetWorkflowPromptBuilder.GetSetSelectionConfirmPrompt(
            contract,
            "de",
            "Farben",
            "rot, blau",
            PolitenessLevel.Formal);

        Assert.Contains(SetExitCueMarker, perTurnPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain(SetStructureHintMarker, perTurnPrompt, StringComparison.Ordinal);
    }

    private static FormContract CreateSetContract(params (string FieldId, bool IsSet)[] fields)
        => CreateTeachingContract(fields.Select(spec => (
            spec.FieldId,
            spec.IsSet ? """{"kind":"set","minSelected":2,"maxSelected":4}""" : """{"kind":"string"}""")).ToArray());
}
