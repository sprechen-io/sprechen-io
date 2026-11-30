using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionEntryPromptFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldInteractionHandlerTests))]
public sealed class FormVoiceCommandFieldInteractionHandlerDateTeachingTests
{
    // Kennzeichnet die Strukturerklärung, die im reinen Datumsbeispiel fehlt.
    private const string DateStructureHintMarker = "vollständiges Datum";

    private const string DateExamplePhrase = "achter Januar neunzehnhundertachtzig";

    [Fact]
    public async Task HandleAsync_FirstDateFieldInSession_ProactivelyTeachesDateStructureWithExample()
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateDateContract(("birthDate", IsDate: true));

        var entryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);

        Assert.Contains(DateStructureHintMarker, entryPrompt, StringComparison.Ordinal);
        Assert.Contains(DateExamplePhrase, entryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_LaterDateFieldInSameSession_SpeaksOnlyExampleWithoutStructureHint()
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateDateContract(("birthDate", IsDate: true), ("startDate", IsDate: true));

        var firstEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);
        var laterEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 1, session, stateTracker);

        Assert.Contains(DateStructureHintMarker, firstEntryPrompt, StringComparison.Ordinal);

        Assert.DoesNotContain(DateStructureHintMarker, laterEntryPrompt, StringComparison.Ordinal);
        Assert.Contains(DateExamplePhrase, laterEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_ReEnteringTheSameDateField_DoesNotRepeatTheStructureHint()
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateDateContract(("birthDate", IsDate: true));

        var firstEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);
        var reEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);

        Assert.Contains(DateStructureHintMarker, firstEntryPrompt, StringComparison.Ordinal);

        Assert.DoesNotContain(DateStructureHintMarker, reEntryPrompt, StringComparison.Ordinal);
        Assert.Contains(DateExamplePhrase, reEntryPrompt, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public async Task HandleAsync_DateRecognitionFailureReprompt_ReTeachesStructureAndThenClearsTheMarker(string isoCode)
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateDateContract(("birthDate", IsDate: true));
        var structuralHint = FormDateEntryExamplePromptBuilder.GetDateEntryDecompositionHintPrompt(
            contract,
            isoCode,
            new VoiceDialogSettings().GetPolitenessLevel());

        var firstEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker, isoCode);
        var normalReEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker, isoCode);
        stateTracker.ArmStructuralTeachingReteach("birthDate");
        var failureReprompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker, isoCode);
        var afterFailurePrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker, isoCode);

        Assert.False(string.IsNullOrWhiteSpace(structuralHint));
        Assert.Contains(structuralHint!, firstEntryPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain(structuralHint!, normalReEntryPrompt, StringComparison.Ordinal);
        Assert.Contains(structuralHint!, failureReprompt, StringComparison.Ordinal);
        Assert.DoesNotContain(structuralHint!, afterFailurePrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_DateReteachMarkerForDifferentField_DoesNotLiftCurrentFieldAndPreservesMarker()
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateDateContract(("birthDate", IsDate: true), ("startDate", IsDate: true));

        var firstEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);
        stateTracker.ArmStructuralTeachingReteach("birthDate");
        var otherDatePrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 1, session, stateTracker);
        var originalDatePrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);

        Assert.Contains(DateStructureHintMarker, firstEntryPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain(DateStructureHintMarker, otherDatePrompt, StringComparison.Ordinal);
        Assert.Contains(DateStructureHintMarker, originalDatePrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_NonDateField_NeverTeachesDateStructure_AndDoesNotConsumeTheLatch()
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateDateContract(("name", IsDate: false), ("birthDate", IsDate: true));

        var nonDateEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);
        var dateEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 1, session, stateTracker);

        Assert.DoesNotContain(DateStructureHintMarker, nonDateEntryPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain(DateExamplePhrase, nonDateEntryPrompt, StringComparison.Ordinal);

        Assert.Contains(DateStructureHintMarker, dateEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_NonStructuralReteachMarker_ConsumesHarmlesslyWithoutSpendingTheDateLatch()
    {
        var session = new EvaluationSession("test-session", EvaluationChannel.Voice, "test-app", "form-1");
        var stateTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, session);
        var contract = CreateDateContract(("name", IsDate: false), ("birthDate", IsDate: true));

        stateTracker.ArmStructuralTeachingReteach("name");
        var nonDateEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, session, stateTracker);
        var dateEntryPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 1, session, stateTracker);

        Assert.DoesNotContain(DateStructureHintMarker, nonDateEntryPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain(DateExamplePhrase, nonDateEntryPrompt, StringComparison.Ordinal);
        Assert.False(stateTracker.ConsumeStructuralTeachingReteach("name"));
        Assert.Contains(DateStructureHintMarker, dateEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_NewSession_ReArmsDateStructureTeaching()
    {
        // Jede Sitzung erhält einen eigenen Zustandstracker für die einmaligen Erläuterungen.
        var contract = CreateDateContract(("birthDate", IsDate: true));

        var firstSession = new EvaluationSession("session-1", EvaluationChannel.Voice, "test-app", "form-1");
        var firstTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, firstSession);
        var firstSessionPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, firstSession, firstTracker);

        var secondSession = new EvaluationSession("session-2", EvaluationChannel.Voice, "test-app", "form-1");
        var secondTracker = new FormVoiceCommandStateTracker(new Mock<IEvaluationTelemetry>().Object, secondSession);
        var secondSessionPrompt = await EnterFieldAndCaptureEntryPromptAsync(contract, fieldIndex: 0, secondSession, secondTracker);

        Assert.Contains(DateStructureHintMarker, firstSessionPrompt, StringComparison.Ordinal);
        Assert.Contains(DateStructureHintMarker, secondSessionPrompt, StringComparison.Ordinal);
    }

    private static FormContract CreateDateContract(params (string FieldId, bool IsDate)[] fields)
        => CreateTeachingContract(fields.Select(spec => (
            spec.FieldId,
            spec.IsDate ? """{"kind":"date"}""" : """{"kind":"string"}""")).ToArray());
}
