using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionFixture;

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
        var teaching = new FormDateTimeTeachingSession(CreateDateContract(("birthDate", IsDate: true)));

        var entryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);

        Assert.Contains(DateStructureHintMarker, entryPrompt, StringComparison.Ordinal);
        Assert.Contains(DateExamplePhrase, entryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_LaterDateFieldInSameSession_SpeaksOnlyExampleWithoutStructureHint()
    {
        var teaching = new FormDateTimeTeachingSession(CreateDateContract(("birthDate", IsDate: true), ("startDate", IsDate: true)));

        var firstEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);
        var laterEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 1);

        Assert.Contains(DateStructureHintMarker, firstEntryPrompt, StringComparison.Ordinal);

        Assert.DoesNotContain(DateStructureHintMarker, laterEntryPrompt, StringComparison.Ordinal);
        Assert.Contains(DateExamplePhrase, laterEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_ReEnteringTheSameDateField_DoesNotRepeatTheStructureHint()
    {
        var teaching = new FormDateTimeTeachingSession(CreateDateContract(("birthDate", IsDate: true)));

        var firstEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);
        var reEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);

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
        var teaching = new FormDateTimeTeachingSession(CreateDateContract(("birthDate", IsDate: true)));
        var structuralHint = FormDateEntryExamplePromptBuilder.GetDateEntryDecompositionHintPrompt(
            teaching.Contract,
            isoCode,
            new VoiceDialogSettings().GetPolitenessLevel());

        var firstEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0, isoCode);
        var normalReEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0, isoCode);
        teaching.StateTracker.ArmStructuralTeachingReteach("birthDate");
        var failureReprompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0, isoCode);
        var afterFailurePrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0, isoCode);

        Assert.False(string.IsNullOrWhiteSpace(structuralHint));
        Assert.Contains(structuralHint!, firstEntryPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain(structuralHint!, normalReEntryPrompt, StringComparison.Ordinal);
        Assert.Contains(structuralHint!, failureReprompt, StringComparison.Ordinal);
        Assert.DoesNotContain(structuralHint!, afterFailurePrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_DateReteachMarkerForDifferentField_DoesNotLiftCurrentFieldAndPreservesMarker()
    {
        var teaching = new FormDateTimeTeachingSession(CreateDateContract(("birthDate", IsDate: true), ("startDate", IsDate: true)));

        var firstEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);
        teaching.StateTracker.ArmStructuralTeachingReteach("birthDate");
        var otherDatePrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 1);
        var originalDatePrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);

        Assert.Contains(DateStructureHintMarker, firstEntryPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain(DateStructureHintMarker, otherDatePrompt, StringComparison.Ordinal);
        Assert.Contains(DateStructureHintMarker, originalDatePrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_NonDateField_NeverTeachesDateStructure_AndDoesNotConsumeTheLatch()
    {
        var teaching = new FormDateTimeTeachingSession(CreateDateContract(("name", IsDate: false), ("birthDate", IsDate: true)));

        var nonDateEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);
        var dateEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 1);

        Assert.DoesNotContain(DateStructureHintMarker, nonDateEntryPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain(DateExamplePhrase, nonDateEntryPrompt, StringComparison.Ordinal);

        Assert.Contains(DateStructureHintMarker, dateEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_NonStructuralReteachMarker_ConsumesHarmlesslyWithoutSpendingTheDateLatch()
    {
        var teaching = new FormDateTimeTeachingSession(CreateDateContract(("name", IsDate: false), ("birthDate", IsDate: true)));

        teaching.StateTracker.ArmStructuralTeachingReteach("name");
        var nonDateEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);
        var dateEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 1);

        Assert.DoesNotContain(DateStructureHintMarker, nonDateEntryPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain(DateExamplePhrase, nonDateEntryPrompt, StringComparison.Ordinal);
        Assert.False(teaching.StateTracker.ConsumeStructuralTeachingReteach("name"));
        Assert.Contains(DateStructureHintMarker, dateEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_NewSession_ReArmsDateStructureTeaching()
    {
        // Jede Sitzung erhält einen eigenen Zustandstracker für die einmaligen Erläuterungen.
        var contract = CreateDateContract(("birthDate", IsDate: true));

        var firstSession = new FormDateTimeTeachingSession(contract, "session-1");
        var firstSessionPrompt = await firstSession.CaptureEntryPromptAsync(fieldIndex: 0);

        var secondSession = new FormDateTimeTeachingSession(contract, "session-2");
        var secondSessionPrompt = await secondSession.CaptureEntryPromptAsync(fieldIndex: 0);

        Assert.Contains(DateStructureHintMarker, firstSessionPrompt, StringComparison.Ordinal);
        Assert.Contains(DateStructureHintMarker, secondSessionPrompt, StringComparison.Ordinal);
    }

    private static FormContract CreateDateContract(params (string FieldId, bool IsDate)[] fields)
        => CreateTeachingContract(fields.Select(spec => (
            spec.FieldId,
            spec.IsDate ? """{"kind":"date"}""" : """{"kind":"string"}""")).ToArray());
}
