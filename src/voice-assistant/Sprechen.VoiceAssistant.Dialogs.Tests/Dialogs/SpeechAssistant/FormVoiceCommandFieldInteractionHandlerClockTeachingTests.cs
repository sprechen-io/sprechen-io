using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandFieldInteractionHandlerTests))]
public sealed class FormVoiceCommandFieldInteractionHandlerClockTeachingTests
{
    // Kennzeichnet die Erklärung des Uhrzeitformats, die im reinen Beispiel fehlt.
    private const string TimeStructureHintMarker = "24-Stunden-Format";

    private const string TimeExamplePhrase = "14:30";

    private const string TimeValueType = """{"kind":"time"}""";

    [Fact]
    public async Task HandleAsync_FirstTimeFieldInSession_TeachesClockConventionWithExample()
    {
        var teaching = new FormDateTimeTeachingSession(CreateTeachingContract(("startTime", TimeValueType)));

        var entryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);

        Assert.Contains(TimeStructureHintMarker, entryPrompt, StringComparison.Ordinal);
        Assert.Contains(TimeExamplePhrase, entryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_LaterTimeFieldInSameSession_SpeaksOnlyExampleWithoutClockHint()
    {
        var teaching = new FormDateTimeTeachingSession(CreateTeachingContract(
            ("startTime", TimeValueType), ("endTime", TimeValueType)));

        var firstEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);
        var laterEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 1);

        Assert.Contains(TimeStructureHintMarker, firstEntryPrompt, StringComparison.Ordinal);

        Assert.DoesNotContain(TimeStructureHintMarker, laterEntryPrompt, StringComparison.Ordinal);
        Assert.Contains(TimeExamplePhrase, laterEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_ReEnteringTheSameTimeField_DoesNotRepeatTheClockHint()
    {
        var teaching = new FormDateTimeTeachingSession(CreateTeachingContract(("startTime", TimeValueType)));

        var firstEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);
        var reEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);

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
        var teaching = new FormDateTimeTeachingSession(CreateTeachingContract(("startTime", TimeValueType)));
        var structuralHint = FormTimeEntryExamplePromptBuilder.GetTimeEntryStructureHintPrompt(
            teaching.Contract,
            isoCode,
            new VoiceDialogSettings().GetPolitenessLevel());

        var (firstEntryPrompt, normalReEntryPrompt, failureReprompt, afterFailurePrompt) =
            await teaching.CaptureStructuralReteachPromptsAsync("startTime", isoCode);

        Assert.False(string.IsNullOrWhiteSpace(structuralHint));
        Assert.Contains(structuralHint!, firstEntryPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain(structuralHint!, normalReEntryPrompt, StringComparison.Ordinal);
        Assert.Contains(structuralHint!, failureReprompt, StringComparison.Ordinal);
        Assert.DoesNotContain(structuralHint!, afterFailurePrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_NonTimeField_NeverTeachesTimeStructure_AndDoesNotConsumeTheLatch()
    {
        var teaching = new FormDateTimeTeachingSession(CreateTeachingContract(
            ("name", """{"kind":"string"}"""), ("startTime", TimeValueType)));

        var nonTimeEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);
        var timeEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 1);

        Assert.DoesNotContain(TimeStructureHintMarker, nonTimeEntryPrompt, StringComparison.Ordinal);

        Assert.Contains(TimeStructureHintMarker, timeEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_NewSession_ReArmsTimeStructureTeaching()
    {
        // Ein neuer Zustandstracker erlaubt die Uhrzeiterklärung auch in der zweiten Sitzung.
        var contract = CreateTeachingContract(("startTime", TimeValueType));

        var (firstSessionPrompt, secondSessionPrompt) =
            await FormDateTimeTeachingSession.CaptureFirstEntryInTwoSessionsAsync(contract);

        Assert.Contains(TimeStructureHintMarker, firstSessionPrompt, StringComparison.Ordinal);
        Assert.Contains(TimeStructureHintMarker, secondSessionPrompt, StringComparison.Ordinal);
    }
}
