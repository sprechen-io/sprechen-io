using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionEntryPromptFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldInteractionHandlerTests))]
public sealed class FormVoiceCommandFieldInteractionHandlerClockTeachingTests
{
    // Kennzeichnet die Erklärung des Uhrzeitformats, die im reinen Beispiel fehlt.
    private const string TimeStructureHintMarker = "24-Stunden-Format";

    private const string TimeExamplePhrase = "14:30";

    [Fact]
    public async Task HandleAsync_FirstTimeFieldInSession_TeachesClockConventionWithExample()
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateTimeContract(("startTime", IsTime: true));

        var entryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);

        Assert.Contains(TimeStructureHintMarker, entryPrompt, StringComparison.Ordinal);
        Assert.Contains(TimeExamplePhrase, entryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_LaterTimeFieldInSameSession_SpeaksOnlyExampleWithoutClockHint()
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateTimeContract(("startTime", IsTime: true), ("endTime", IsTime: true));

        var firstEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);
        var laterEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 1, session, stateTracker);

        Assert.Contains(TimeStructureHintMarker, firstEntryPrompt, StringComparison.Ordinal);

        Assert.DoesNotContain(TimeStructureHintMarker, laterEntryPrompt, StringComparison.Ordinal);
        Assert.Contains(TimeExamplePhrase, laterEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_ReEnteringTheSameTimeField_DoesNotRepeatTheClockHint()
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateTimeContract(("startTime", IsTime: true));

        var firstEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);
        var reEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);

        Assert.Contains(TimeStructureHintMarker, firstEntryPrompt, StringComparison.Ordinal);

        Assert.DoesNotContain(TimeStructureHintMarker, reEntryPrompt, StringComparison.Ordinal);
        Assert.Contains(TimeExamplePhrase, reEntryPrompt, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public async Task HandleAsync_TimeRecognitionFailureReprompt_ReTeachesStructureAndThenClearsTheMarker(string isoCode)
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateTimeContract(("startTime", IsTime: true));
        var structuralHint = FormTimeEntryExamplePromptBuilder.GetTimeEntryStructureHintPrompt(
            contract,
            isoCode,
            new VoiceDialogSettings().GetPolitenessLevel());

        var firstEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker, isoCode);
        var normalReEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker, isoCode);
        stateTracker.ArmStructuralTeachingReteach("startTime");
        var failureReprompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker, isoCode);
        var afterFailurePrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker, isoCode);

        Assert.False(string.IsNullOrWhiteSpace(structuralHint));
        Assert.Contains(structuralHint!, firstEntryPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain(structuralHint!, normalReEntryPrompt, StringComparison.Ordinal);
        Assert.Contains(structuralHint!, failureReprompt, StringComparison.Ordinal);
        Assert.DoesNotContain(structuralHint!, afterFailurePrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_NonTimeField_NeverTeachesTimeStructure_AndDoesNotConsumeTheLatch()
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateTimeContract(("name", IsTime: false), ("startTime", IsTime: true));

        var nonTimeEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);
        var timeEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 1, session, stateTracker);

        Assert.DoesNotContain(TimeStructureHintMarker, nonTimeEntryPrompt, StringComparison.Ordinal);

        Assert.Contains(TimeStructureHintMarker, timeEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_NewSession_ReArmsTimeStructureTeaching()
    {
        // Ein neuer Zustandstracker erlaubt die Uhrzeiterklärung auch in der zweiten Sitzung.
        var contract = CreateTimeContract(("startTime", IsTime: true));

        var firstSession = new EvaluationSession("session-1", EvaluationChannel.Voice, "test-app", "form-1");
        var firstTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, firstSession);
        var firstSessionPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, firstSession, firstTracker);

        var secondSession = new EvaluationSession("session-2", EvaluationChannel.Voice, "test-app", "form-1");
        var secondTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, secondSession);
        var secondSessionPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, secondSession, secondTracker);

        Assert.Contains(TimeStructureHintMarker, firstSessionPrompt, StringComparison.Ordinal);
        Assert.Contains(TimeStructureHintMarker, secondSessionPrompt, StringComparison.Ordinal);
    }

    private static FormContract CreateTimeContract(params (string FieldId, bool IsTime)[] fields)
        => CreateTeachingContract(fields.Select(spec => (
            spec.FieldId,
            spec.IsTime ? """{"kind":"time"}""" : """{"kind":"string"}""")).ToArray());
}
