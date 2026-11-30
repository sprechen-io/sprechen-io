using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSingleFieldConstraintFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogConstraintRetryTests
{
    // Diese Fälle liefern typgültige Werte, die eine Formularbedingung verletzen. Ein Parserfehler wird gesondert geprüft, damit beide Fehlerklassen unterscheidbar bleiben.

    [Fact]
    public async Task ExecuteAsync_WhenOneOfValueOutOfSet_RejectsAndRepromptsUntilValidValue()
    {
        var contract = CreateSingleConstraintStringContract(
            "oneOfForm",
            "favoriteColor",
            "Lieblingsfarbe",
            new ConstraintDefinition
            {
                ConstraintId = "colorOneOf",
                Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = FieldId.From("favoriteColor") },
                Severity = ConstraintSeverity.Error,
                Code = "form.oneOf.invalid",
                Message = new LocalizedText { ["de"] = "Diese Farbe ist nicht zulässig." },
                Remediation = new LocalizedText { ["de"] = "Bitte rotes Auto oder blaues Auto nennen." },
                Kind = ConstraintKind.OneOf,
                AdditionalProperties = new Dictionary<string, JsonElement>
                {
                    ["values"] = JsonDocument.Parse("[\"rotes Auto\",\"blaues Auto\"]").RootElement
                }
            });

        var result = await RunSingleFieldRejectThenAcceptAsync(
            contract,
            violatingValue: "gruenes Auto",
            validValue: "rotes Auto");

        AssertConstraintViolationTrackedAndReprompted(result, "form.oneOf.invalid", "favoriteColor", "Lieblingsfarbe");
        Assert.Equal("rotes Auto", result.DialogResult.ValuesByVariableId["favoriteColor"]);
    }

    [Fact]
    public async Task ExecuteAsync_WhenNumericRangeValueOutOfRange_RejectsAndRepromptsUntilValidValue()
    {
        var contract = CreateSingleConstraintIntegerContract(
            "rangeForm",
            "guests",
            "Personenzahl",
            new ConstraintDefinition
            {
                ConstraintId = "guestsRange",
                Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = FieldId.From("guests") },
                Severity = ConstraintSeverity.Error,
                Code = "form.range.invalid",
                Message = new LocalizedText { ["de"] = "Die Personenzahl muss zwischen 1 und 10 liegen." },
                Kind = ConstraintKind.Range,
                AdditionalProperties = new Dictionary<string, JsonElement>
                {
                    [ConstraintPropertyNames.Min] = JsonDocument.Parse("1").RootElement,
                    [ConstraintPropertyNames.Max] = JsonDocument.Parse("10").RootElement
                }
            });

        var result = await RunSingleFieldRejectThenAcceptAsync(
            contract,
            violatingValue: "99",
            validValue: "5");

        AssertConstraintViolationTrackedAndReprompted(result, "form.range.invalid", "guests", "Personenzahl");
        Assert.Equal("5", result.DialogResult.ValuesByVariableId["guests"]);
    }

    [Fact]
    public async Task ExecuteAsync_WhenNumericMaxExceeded_RejectsAndRepromptsUntilValidValue()
    {
        var contract = CreateSingleConstraintIntegerContract(
            "maxForm",
            "age",
            "Alter",
            new ConstraintDefinition
            {
                ConstraintId = "ageMax",
                Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = FieldId.From("age") },
                Severity = ConstraintSeverity.Error,
                Code = "form.max.invalid",
                Message = new LocalizedText { ["de"] = "Das Alter darf höchstens 120 sein." },
                Kind = ConstraintKind.Max,
                AdditionalProperties = new Dictionary<string, JsonElement>
                {
                    [ConstraintPropertyNames.Max] = JsonDocument.Parse("120").RootElement
                }
            });

        var result = await RunSingleFieldRejectThenAcceptAsync(
            contract,
            violatingValue: "200",
            validValue: "30");

        AssertConstraintViolationTrackedAndReprompted(result, "form.max.invalid", "age", "Alter");
        Assert.Equal("30", result.DialogResult.ValuesByVariableId["age"]);
    }

    [Fact]
    public async Task ExecuteAsync_WhenMinLengthTooShort_RejectsAndRepromptsUntilValidValue()
    {
        var contract = CreateSingleConstraintStringContract(
            "minLengthForm",
            "comment",
            "Kommentar",
            new ConstraintDefinition
            {
                ConstraintId = "commentMinLength",
                Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = FieldId.From("comment") },
                Severity = ConstraintSeverity.Error,
                Code = "form.minLength.invalid",
                Message = new LocalizedText { ["de"] = "Der Kommentar ist zu kurz." },
                Kind = ConstraintKind.MinLength,
                AdditionalProperties = new Dictionary<string, JsonElement>
                {
                    ["minLength"] = JsonDocument.Parse("10").RootElement
                }
            });

        var result = await RunSingleFieldRejectThenAcceptAsync(
            contract,
            violatingValue: "kurz",
            validValue: "ausreichend langer Kommentar");

        AssertConstraintViolationTrackedAndReprompted(result, "form.minLength.invalid", "comment", "Kommentar");
        Assert.Equal("ausreichend langer Kommentar", result.DialogResult.ValuesByVariableId["comment"]);
    }

    [Fact]
    public async Task ExecuteAsync_WhenMaxLengthExceeded_RejectsAndRepromptsUntilValidValue()
    {
        var contract = CreateSingleConstraintStringContract(
            "maxLengthForm",
            "nickname",
            "Spitzname",
            new ConstraintDefinition
            {
                ConstraintId = "nicknameMaxLength",
                Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = FieldId.From("nickname") },
                Severity = ConstraintSeverity.Error,
                Code = "form.maxLength.invalid",
                Message = new LocalizedText { ["de"] = "Der Spitzname ist zu lang." },
                Kind = ConstraintKind.MaxLength,
                AdditionalProperties = new Dictionary<string, JsonElement>
                {
                    ["maxLength"] = JsonDocument.Parse("8").RootElement
                }
            });

        var result = await RunSingleFieldRejectThenAcceptAsync(
            contract,
            violatingValue: "viel zu langer spitzname",
            validValue: "kurz");

        AssertConstraintViolationTrackedAndReprompted(result, "form.maxLength.invalid", "nickname", "Spitzname");
        Assert.Equal("kurz", result.DialogResult.ValuesByVariableId["nickname"]);
    }

    [Fact]
    public async Task ExecuteAsync_WhenPatternViolated_RejectsAndRepromptsUntilValidValue()
    {
        var contract = CreateSingleConstraintStringContract(
            "patternForm",
            "postalCode",
            "Postleitzahl",
            new ConstraintDefinition
            {
                ConstraintId = "postalCodePattern",
                Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = FieldId.From("postalCode") },
                Severity = ConstraintSeverity.Error,
                Code = "form.pattern.invalid",
                Message = new LocalizedText { ["de"] = "Die Postleitzahl ist ungültig." },
                Kind = ConstraintKind.Pattern,
                AdditionalProperties = new Dictionary<string, JsonElement>
                {
                    ["pattern"] = JsonSerializer.SerializeToDocument("^[0-9]{5}$").RootElement
                }
            });

        var result = await RunSingleFieldRejectThenAcceptAsync(
            contract,
            violatingValue: "abcde",
            validValue: "10115");

        AssertConstraintViolationTrackedAndReprompted(result, "form.pattern.invalid", "postalCode", "Postleitzahl");
        Assert.Equal("10115", result.DialogResult.ValuesByVariableId["postalCode"]);
    }

    // Ziffer 3 und Zahlwort drei müssen beide die exakte Bereichsbedingung [3, 3] erfüllen.
    [Theory]
    [InlineData("3")]
    [InlineData("drei")]
    public async Task ExecuteAsync_WhenIntegerRangeExact_SpokenValuePasses(string validValue)
    {
        var contract = CreateSingleConstraintIntegerContract(
            "rangeForm",
            "quantity",
            "Anzahl",
            new ConstraintDefinition
            {
                ConstraintId = "quantityRange",
                Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = FieldId.From("quantity") },
                Severity = ConstraintSeverity.Error,
                Code = "form.range.invalid",
                Message = new LocalizedText { ["de"] = "Die Anzahl ist ungültig." },
                Kind = ConstraintKind.Range,
                AdditionalProperties = new Dictionary<string, JsonElement>
                {
                    ["min"] = JsonDocument.Parse("3").RootElement,
                    ["max"] = JsonDocument.Parse("3").RootElement
                }
            });

        var result = await RunSingleFieldRejectThenAcceptAsync(
            contract,
            violatingValue: "5",
            validValue: validValue);

        AssertConstraintViolationTrackedAndReprompted(result, "form.range.invalid", "quantity", "Anzahl");
        Assert.Equal("3", result.DialogResult.ValuesByVariableId["quantity"]);
    }

    private static void AssertConstraintViolationTrackedAndReprompted(
        FormVoiceCommandRejectThenAcceptResult result,
        string expectedErrorCode,
        string fieldId,
        string fieldLabel)
    {
        Assert.True(result.DialogResult.WasSubmitted);

        // error_code enthält die stabile Bedeutung der verletzten Bedingung, nicht die Kennung ihrer konkreten Regelinstanz.
        var violationCall = Assert.Single(
            result.Telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackConstraintViolation)
                && call.StringArguments.Contains(expectedErrorCode));
        Assert.Contains(fieldId, violationCall.StringArguments);

        // Der erneute Feldaufruf wird an der Bezeichnung in der Orientierungszeile erkannt, nicht an einem Ansagepräfix.
        var fieldPrompts = result.TextToSpeech.Calls
            .Where(call => call.Text.Contains($"heißt {fieldLabel}.", StringComparison.Ordinal))
            .ToArray();
        Assert.True(
            fieldPrompts.Length >= 2,
            $"Expected the field to be re-prompted after the violation. Prompts={string.Join(" || ", result.TextToSpeech.Calls.Select(call => call.Text))}");
    }
}
