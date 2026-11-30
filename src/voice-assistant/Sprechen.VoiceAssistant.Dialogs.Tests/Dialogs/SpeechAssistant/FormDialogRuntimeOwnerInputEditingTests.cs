using System.Collections.Immutable;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormDialogRuntimeContractFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection("Form dialog runtime owner")]
public sealed class FormDialogRuntimeOwnerInputEditingTests
{
    [Fact]
    public async Task TryApplyTranscript_WhenSingleSelect_SetsCanonicalCode()
    {
        var contract = CreateSingleSelectContract();
        IFormDialogRuntime interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);

        var result = await interpreter.TryApplyTranscriptAsync("Deutschland");

        Assert.True(result.ValueCaptured);

        var values = (await interpreter.GetValuesSnapshotAsync());
        Assert.Equal("DE", values["country"]);
    }

    [Fact]
    public async Task TrySetFocusedFieldInputMode_WhenSpellingIsSet_OverridesFieldInputMode()
    {
        var contract = CreateRequiredContract();
        IFormDialogRuntime interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);

        Assert.Equal(InputMode.Voice, (await interpreter.GetFocusedFieldAsync()).InputMode);

        Assert.True(await interpreter.TrySetFocusedFieldInputModeAsync(InputModes.Spelling));

        var field = await interpreter.GetFocusedFieldAsync();
        Assert.Equal(InputMode.Spelling, field.InputMode);
    }

    [Fact]
    public async Task TrySetFocusedFieldInputMode_WhenModeUnsupportedForFieldType_ReturnsFalseAndPreservesPreviousOverride()
    {
        // Für ein boolesches Feld wird Buchstabieren abgelehnt; die Tastatureingabe bleibt eingestellt.
        var contract = CreateRequiredContract();
        contract.Variables[0].ValueType = JsonDocument.Parse("""{"kind":"boolean"}""").RootElement;
        IFormDialogRuntime interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);
        Assert.True(await interpreter.TrySetFocusedFieldInputModeAsync(InputModes.Keyboard));

        var result = await interpreter.TrySetFocusedFieldInputModeAsync(InputModes.Spelling);

        Assert.False(result);
        Assert.Equal(InputMode.Keyboard, (await interpreter.GetFocusedFieldAsync()).InputMode);
    }

    [Fact]
    public async Task TrySetFocusedFieldInputMode_WhenFieldIsSecret_ReturnsFalseForMicrophoneModes()
    {
        // Für die Geheimhaltungsstufe Secret muss der Wechsel zum Buchstabieren abgelehnt werden.
        var contract = CreateRequiredContract();
        contract.Variables[0].PrivacyClass = PrivacyClass.Secret;
        IFormDialogRuntime interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);

        var result = await interpreter.TrySetFocusedFieldInputModeAsync(InputModes.Spelling);

        Assert.False(result);
        Assert.Equal(InputMode.Voice, (await interpreter.GetFocusedFieldAsync()).InputMode);
    }

    [Fact]
    public async Task TrySetFocusedFieldInputMode_WhenFieldNotEditable_ReturnsFalse()
    {
        // Ein zur Laufzeit schreibgeschütztes Feld darf nicht zum Buchstabiermodus wechseln.
        var contract = CreateRequiredContract();
        var interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);
        IFormDialogRuntime runtime = interpreter;
        interpreter.MutableState.SetFieldReadOnly(FieldId.From("nameField"), readOnly: true);

        var result = await runtime.TrySetFocusedFieldInputModeAsync(InputModes.Spelling);

        Assert.False(result);
        Assert.Equal(InputMode.Voice, (await runtime.GetFocusedFieldAsync()).InputMode);
    }

    private static FormContract CreateSingleSelectContract()
    {
        var valueTypeJson = """
            {
              "kind": "enum",
              "values": [
                { "code": "DE", "displayName": { "de": "Deutschland" } },
                { "code": "US", "displayName": { "de": "Vereinigte Staaten" } }
              ]
            }
            """;

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "test",
            FormId = FormId.From("single-choice"),
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("country"),
                    Name = "country",
                    ValueType = JsonDocument.Parse(valueTypeJson).RootElement
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("countryField"),
                    VariableId = VariableId.From("country"),
                    Label = new LocalizedText { ["de"] = "Land" },
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("countryField") }]
                }
            ]
        };
    }
}
