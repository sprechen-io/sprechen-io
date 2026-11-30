using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSingleFieldConstraintFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogAllowedValueTests
{
    // Optionslabels werden auf Codes abgebildet; erst der Code wird gegen oneOf geprüft.
    [Theory]
    [InlineData("e-mail")]
    [InlineData("e-mail bitte")]
    public async Task ExecuteAsync_WhenEnumOptionNamedByLabel_ResolvesTheOptionCode(string validValue)
    {
        var enumValueType = JsonDocument.Parse(
            "{\"kind\":\"enum\",\"values\":[" +
            "{\"code\":\"email\",\"displayName\":{\"de\":\"E-Mail\"}}," +
            "{\"code\":\"phone\",\"displayName\":{\"de\":\"Telefon\"}}," +
            "{\"code\":\"letter\",\"displayName\":{\"de\":\"Brief\"}}]}").RootElement;
        var contract = new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "enum-form",
            FormId = FormId.From("enum-form"),
            DisplayName = new LocalizedText { ["de"] = "Kontaktkanal" },
            DefaultLanguage = "de",
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("contactChannel"),
                    Name = "contactChannel",
                    ValueType = enumValueType
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("contactChannel"),
                    VariableId = VariableId.From("contactChannel"),
                    Label = new LocalizedText { ["de"] = "Kontaktkanal" },
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = [new FieldGroupMember { Kind = MemberKinds.Field, FieldId = FieldId.From("contactChannel") }]
                }
            ],
            Constraints =
            [
                new ConstraintDefinition
                {
                    ConstraintId = "channelOneOf",
                    Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = FieldId.From("contactChannel") },
                    Severity = ConstraintSeverity.Error,
                    Code = "form.oneOf.invalid",
                    Message = new LocalizedText { ["de"] = "Der Kontaktkanal ist ungültig." },
                    Kind = ConstraintKind.OneOf,
                    AdditionalProperties = new Dictionary<string, JsonElement>
                    {
                        ["values"] = JsonDocument.Parse("[\"email\"]").RootElement
                    }
                }
            ]
        };

        var result = await RunSingleFieldRejectThenAcceptAsync(
            contract,
            violatingValue: "brief",
            validValue: validValue);

        Assert.Equal("email", result.DialogResult.ValuesByVariableId["contactChannel"]);
    }

    // Gesprochene deutsche Uhrzeiten werden vor oneOf nach HH:mm normalisiert.
    [Theory]
    [InlineData("vierzehn uhr dreißig")]
    [InlineData("14 uhr 30")]
    public async Task ExecuteAsync_WhenTimeOneOf_SpokenTime_EvaluatesAgainstTheGate(string validValue)
    {
        var contract = CreateSingleConstraintContract(
            "timeForm",
            "callbackTime",
            "Uhrzeit",
            "time",
            new ConstraintDefinition
            {
                ConstraintId = "timeOneOf",
                Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = FieldId.From("callbackTime") },
                Severity = ConstraintSeverity.Error,
                Code = "form.oneOf.invalid",
                Message = new LocalizedText { ["de"] = "Die Uhrzeit ist ungültig." },
                Kind = ConstraintKind.OneOf,
                AdditionalProperties = new Dictionary<string, JsonElement>
                {
                    ["values"] = JsonSerializer.SerializeToDocument(new[] { "14:30" }).RootElement
                }
            });

        var result = await RunSingleFieldRejectThenAcceptAsync(
            contract,
            violatingValue: "neun uhr",
            validValue: validValue);

        Assert.Equal("14:30", result.DialogResult.ValuesByVariableId["callbackTime"]);
    }

    // Das jahrlose Datum wird vor oneOf ergänzt. Die Fixture erwartet fünfzehnter märz als 2026-03-15; eine entsprechende Datumsuhr wird hier nicht injiziert.
    [Fact]
    public async Task ExecuteAsync_WhenDateOneOf_YearlessSpokenDate_EvaluatesAgainstTheGate()
    {
        var contract = CreateSingleConstraintContract(
            "dateForm",
            "deliveryDate",
            "Datum",
            "date",
            new ConstraintDefinition
            {
                ConstraintId = "dateOneOf",
                Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = FieldId.From("deliveryDate") },
                Severity = ConstraintSeverity.Error,
                Code = "form.oneOf.invalid",
                Message = new LocalizedText { ["de"] = "Das Datum ist ungültig." },
                Kind = ConstraintKind.OneOf,
                AdditionalProperties = new Dictionary<string, JsonElement>
                {
                    ["values"] = JsonSerializer.SerializeToDocument(new[] { "2026-03-15" }).RootElement
                }
            });

        var result = await RunSingleFieldRejectThenAcceptAsync(
            contract,
            violatingValue: "zwölfter märz",
            validValue: "fünfzehnter märz");

        Assert.Equal("2026-03-15", result.DialogResult.ValuesByVariableId["deliveryDate"]);
    }
}
