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
        var contract = CreateSetContract(("colors", IsSet: true));

        var teaching = new FormFieldTeachingSession(contract);
        var entryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);

        Assert.Contains(SetStructureHintMarker, entryPrompt, StringComparison.Ordinal);
        Assert.Contains(SetSelectionCountMarker, entryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_LaterMultiSelectFieldInSameSession_SpeaksOnlySelectionCountWithoutStructureTeaching()
    {
        var contract = CreateSetContract(("colors", IsSet: true), ("toppings", IsSet: true));

        var teaching = new FormFieldTeachingSession(contract);
        var firstEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);
        var laterEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 1);

        Assert.Contains(SetStructureHintMarker, firstEntryPrompt, StringComparison.Ordinal);

        Assert.DoesNotContain(SetStructureHintMarker, laterEntryPrompt, StringComparison.Ordinal);
        Assert.Contains(SetSelectionCountMarker, laterEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_ReEnteringTheSameMultiSelectField_DoesNotRepeatTheStructureTeaching()
    {
        var contract = CreateSetContract(("colors", IsSet: true));

        var teaching = new FormFieldTeachingSession(contract);
        var firstEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);
        var reEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);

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
        var contract = CreateSetContract(("colors", IsSet: true));
        var structuralHint = FormSetWorkflowPromptBuilder.GetSetAccumulationStructurePrompt(
            contract,
            isoCode,
            new VoiceDialogSettings().GetPolitenessLevel());

        var teaching = new FormFieldTeachingSession(contract);
        var (firstEntryPrompt, normalReEntryPrompt, failureReprompt, afterFailurePrompt) =
            await teaching.CaptureStructuralReteachPromptsAsync("colors", isoCode);

        Assert.Contains(structuralHint, firstEntryPrompt, StringComparison.Ordinal);
        Assert.DoesNotContain(structuralHint, normalReEntryPrompt, StringComparison.Ordinal);
        Assert.Contains(structuralHint, failureReprompt, StringComparison.Ordinal);
        Assert.DoesNotContain(structuralHint, afterFailurePrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_NonMultiSelectField_NeverTeachesSetStructure_AndDoesNotConsumeTheLatch()
    {
        var contract = CreateSetContract(("name", IsSet: false), ("colors", IsSet: true));

        var teaching = new FormFieldTeachingSession(contract);
        var nonSetEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 0);
        var setEntryPrompt = await teaching.CaptureEntryPromptAsync(fieldIndex: 1);

        Assert.DoesNotContain(SetStructureHintMarker, nonSetEntryPrompt, StringComparison.Ordinal);

        Assert.Contains(SetStructureHintMarker, setEntryPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task HandleAsync_NewSession_ReArmsSetAccumulationTeaching()
    {
        // Ein neuer Zustandstracker erlaubt die Einführung auch in der zweiten Sitzung.
        var contract = CreateSetContract(("colors", IsSet: true));

        var (firstSessionPrompt, secondSessionPrompt) =
            await FormFieldTeachingSession.CaptureFirstEntryInTwoSessionsAsync(contract);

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
