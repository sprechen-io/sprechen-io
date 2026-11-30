using System.Text.Json;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormContractTestValues;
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
        var contract = CreateSingleConstraintContract(
            "enum-form",
            "enum-form",
            "contactChannel",
            "Kontaktkanal",
            enumValueType,
            CreateGermanFieldErrorConstraint(
                "channelOneOf",
                FieldId.From("contactChannel"),
                ConstraintKind.OneOf,
                "form.oneOf.invalid",
                "Der Kontaktkanal ist ungültig.",
                new Dictionary<string, JsonElement>
                {
                    ["values"] = JsonDocument.Parse("[\"email\"]").RootElement
                }));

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
            CreateGermanFieldErrorConstraint(
                "timeOneOf",
                FieldId.From("callbackTime"),
                ConstraintKind.OneOf,
                "form.oneOf.invalid",
                "Die Uhrzeit ist ungültig.",
                new Dictionary<string, JsonElement>
                {
                    ["values"] = JsonSerializer.SerializeToDocument(new[] { "14:30" }).RootElement
                }));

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
            CreateGermanFieldErrorConstraint(
                "dateOneOf",
                FieldId.From("deliveryDate"),
                ConstraintKind.OneOf,
                "form.oneOf.invalid",
                "Das Datum ist ungültig.",
                new Dictionary<string, JsonElement>
                {
                    ["values"] = JsonSerializer.SerializeToDocument(new[] { "2026-03-15" }).RootElement
                }));

        var result = await RunSingleFieldRejectThenAcceptAsync(
            contract,
            violatingValue: "zwölfter märz",
            validValue: "fünfzehnter märz");

        Assert.Equal("2026-03-15", result.DialogResult.ValuesByVariableId["deliveryDate"]);
    }
}
