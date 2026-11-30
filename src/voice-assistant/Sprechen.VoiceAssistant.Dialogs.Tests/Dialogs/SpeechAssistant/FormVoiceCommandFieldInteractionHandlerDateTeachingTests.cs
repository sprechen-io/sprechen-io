using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldInteractionHandlerTests))]
public sealed class FormVoiceCommandFieldInteractionHandlerDateTeachingTests
{
    // Kennzeichnet die Strukturerklärung, die im reinen Datumsbeispiel fehlt.
    private const string DateStructureHintMarker = "vollständiges Datum";

    private const string DateExamplePhrase = "achter Januar neunzehnhundertachtzig";

    private const string DateValueType = """{"kind":"date"}""";

    [Fact]
    public async Task HandleAsync_FirstDateFieldInSession_ProactivelyTeachesDateStructureWithExample()
    {
        var teaching = new FormDateTimeTeachingSession(CreateTeachingContract(("birthDate", DateValueType)));

        var entryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);

        Assert.Contains(DateStructureHintMarker, entryPrompt, StringComparison.Ordinal);
        Assert.Contains(DateExamplePhrase, entryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_LaterDateFieldInSameSession_SpeaksOnlyExampleWithoutStructureHint()
    {
        var teaching = new FormDateTimeTeachingSession(CreateTeachingContract(
            ("birthDate", DateValueType), ("startDate", DateValueType)));

        var firstEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);
        var laterEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 1);

        Assert.Contains(DateStructureHintMarker, firstEntryPrompt, StringComparison.Ordinal);

        Assert.DoesNotContain(DateStructureHintMarker, laterEntryPrompt, StringComparison.Ordinal);
        Assert.Contains(DateExamplePhrase, laterEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_ReEnteringTheSameDateField_DoesNotRepeatTheStructureHint()
    {
        var teaching = new FormDateTimeTeachingSession(CreateTeachingContract(("birthDate", DateValueType)));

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
        var teaching = new FormDateTimeTeachingSession(CreateTeachingContract(("birthDate", DateValueType)));
        var structuralHint = FormDateEntryExamplePromptBuilder.GetDateEntryDecompositionHintPrompt(
            teaching.Contract,
            isoCode,
            new VoiceDialogSettings().GetPolitenessLevel());

        var (firstEntryPrompt, normalReEntryPrompt, failureReprompt, afterFailurePrompt) =
            await teaching.CaptureStructuralReteachPromptsAsync("birthDate", isoCode);

        Assert.False(string.IsNullOrWhiteSpace(structuralHint));
        Assert.Contains(structuralHint!, firstEntryPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain(structuralHint!, normalReEntryPrompt, StringComparison.Ordinal);
        Assert.Contains(structuralHint!, failureReprompt, StringComparison.Ordinal);
        Assert.DoesNotContain(structuralHint!, afterFailurePrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_DateReteachMarkerForDifferentField_DoesNotLiftCurrentFieldAndPreservesMarker()
    {
        var teaching = new FormDateTimeTeachingSession(CreateTeachingContract(
            ("birthDate", DateValueType), ("startDate", DateValueType)));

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
        var teaching = new FormDateTimeTeachingSession(CreateTeachingContract(
            ("name", """{"kind":"string"}"""), ("birthDate", DateValueType)));

        var nonDateEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);
        var dateEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 1);

        Assert.DoesNotContain(DateStructureHintMarker, nonDateEntryPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain(DateExamplePhrase, nonDateEntryPrompt, StringComparison.Ordinal);

        Assert.Contains(DateStructureHintMarker, dateEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_NonStructuralReteachMarker_ConsumesHarmlesslyWithoutSpendingTheDateLatch()
    {
        var teaching = new FormDateTimeTeachingSession(CreateTeachingContract(
            ("name", """{"kind":"string"}"""), ("birthDate", DateValueType)));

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
        var contract = CreateTeachingContract(("birthDate", DateValueType));

        var (firstSessionPrompt, secondSessionPrompt) =
            await FormDateTimeTeachingSession.CaptureFirstEntryInTwoSessionsAsync(contract);

        Assert.Contains(DateStructureHintMarker, firstSessionPrompt, StringComparison.Ordinal);
        Assert.Contains(DateStructureHintMarker, secondSessionPrompt, StringComparison.Ordinal);
    }
}
