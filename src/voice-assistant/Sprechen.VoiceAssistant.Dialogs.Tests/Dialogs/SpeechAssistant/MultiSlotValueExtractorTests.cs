using System.Collections.Immutable;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft zusätzliche Feldzuordnungen aus abgegrenzten Abschnitten mit Feldname und Wert.
/// Das aktuelle Feld, unpassende Namen und nicht auswertbare Werte werden ausgeschlossen.
/// </summary>
public sealed class MultiSlotValueExtractorTests
{
    [Fact]
    public async Task Extract_WhenDelimitedNonFocusedFieldNamed_ReturnsSingleCandidate()
    {
        IFormDialogAdditionalFieldProposalRuntime interpreter = new FormInterpreterRuntimeOwner(CreateContract(), "de", ImmutableDictionary<string, string>.Empty);

        var candidates = await interpreter.ExtractAdditionalFieldCandidatesAsync("Stadt: Berlin");

        var candidate = Assert.Single(candidates);
        Assert.Equal(FieldId.From("cityField"), candidate.FieldId);
        Assert.Equal("Stadt", candidate.FieldLabel);
        Assert.Equal("Berlin", candidate.ValueSegment);
        Assert.Equal("Berlin", candidate.CanonicalValue);
    }

    [Fact]
    public async Task Extract_WhenFocusedOnlyUtterance_ReturnsEmpty()
    {
        IFormDialogAdditionalFieldProposalRuntime interpreter = new FormInterpreterRuntimeOwner(CreateContract(), "de", ImmutableDictionary<string, string>.Empty);

        Assert.Empty(await interpreter.ExtractAdditionalFieldCandidatesAsync("Max Mustermann"));
    }

    [Fact]
    public async Task Extract_WhenFocusedValueContainsLabelLikeWord_ReturnsEmpty()
    {
        var interpreter = new FormInterpreterRuntimeOwner(CreateContract(), "de", ImmutableDictionary<string, string>.Empty);
        IFormDialogAdditionalFieldProposalRuntime proposals = interpreter;
        Assert.True(await ((IFormDialogValueCaptureInput)interpreter).TrySetFocusToFieldIdAsync("noteField"));

        // Ein Feldname innerhalb eines freien Textes begründet noch keine zusätzliche Zuordnung.
        Assert.Empty(await proposals.ExtractAdditionalFieldCandidatesAsync("Stadt Park ist schoen"));
        // Auch vor einem Doppelpunkt muss der ganze Abschnitt dem Feldnamen entsprechen.
        Assert.Empty(await proposals.ExtractAdditionalFieldCandidatesAsync("Mein Stadt Park: schoen"));
    }

    [Fact]
    public async Task Extract_WhenMultipleDelimitedFieldsNamed_ReturnsCandidatePerField()
    {
        IFormDialogAdditionalFieldProposalRuntime interpreter = new FormInterpreterRuntimeOwner(CreateContract(), "de", ImmutableDictionary<string, string>.Empty);

        var candidates = await interpreter.ExtractAdditionalFieldCandidatesAsync("Stadt: Berlin; PLZ: 10115");

        Assert.Equal(2, candidates.Length);
        Assert.Equal(FieldId.From("cityField"), candidates[0].FieldId);
        Assert.Equal("Berlin", candidates[0].ValueSegment);
        Assert.Equal(FieldId.From("postalCodeField"), candidates[1].FieldId);
        Assert.Equal("10115", candidates[1].ValueSegment);
    }

    [Fact]
    public async Task Extract_WhenNamedFieldIsTheFocusedField_ReturnsEmpty()
    {
        var interpreter = new FormInterpreterRuntimeOwner(CreateContract(), "de", ImmutableDictionary<string, string>.Empty);
        IFormDialogAdditionalFieldProposalRuntime proposals = interpreter;
        Assert.True(await ((IFormDialogValueCaptureInput)interpreter).TrySetFocusToFieldIdAsync("cityField"));

        Assert.Empty(await proposals.ExtractAdditionalFieldCandidatesAsync("Stadt: Berlin"));
    }

    [Fact]
    public async Task Extract_WhenValueDoesNotParseForFieldType_ReturnsEmpty()
    {
        IFormDialogAdditionalFieldProposalRuntime interpreter = new FormInterpreterRuntimeOwner(CreateContract(), "de", ImmutableDictionary<string, string>.Empty);

        Assert.Empty(await interpreter.ExtractAdditionalFieldCandidatesAsync("Geburtstag: kein datum"));
    }

    private static FormContract CreateContract()
    {
        var stringValueType = JsonDocument.Parse("{\"kind\":\"string\"}").RootElement;
        var dateValueType = JsonDocument.Parse("{\"kind\":\"date\"}").RootElement;

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "test",
            FormId = FormId.From("multislot"),
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables =
            [
                GermanFormTestBuilder.CreateVariable(VariableId.From("name"), "name", stringValueType),
                GermanFormTestBuilder.CreateVariable(VariableId.From("city"), "city", stringValueType),
                GermanFormTestBuilder.CreateVariable(VariableId.From("postalCode"), "postalCode", stringValueType),
                GermanFormTestBuilder.CreateVariable(VariableId.From("note"), "note", stringValueType),
                GermanFormTestBuilder.CreateVariable(VariableId.From("birthday"), "birthday", dateValueType)
            ],
            Fields =
            [
                GermanFormTestBuilder.CreateField("nameField", "name", "Name", FieldEditability.UserEditable),
                GermanFormTestBuilder.CreateField("cityField", "city", "Stadt", FieldEditability.UserEditable),
                GermanFormTestBuilder.CreateField("postalCodeField", "postalCode", "PLZ", FieldEditability.UserEditable),
                GermanFormTestBuilder.CreateField("noteField", "note", "Notiz", FieldEditability.UserEditable),
                GermanFormTestBuilder.CreateField(
                    "birthdayField", "birthday", "Geburtstag", FieldEditability.UserEditable)
            ],
            FieldGroups =
            [
                GermanFormTestBuilder.CreateGroup(
                    "main", "Main", "nameField", "cityField", "postalCodeField", "noteField", "birthdayField")
            ]
        };
    }
}
