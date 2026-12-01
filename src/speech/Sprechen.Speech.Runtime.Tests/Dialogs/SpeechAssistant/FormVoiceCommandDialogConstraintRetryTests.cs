using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormContractTestValues;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSingleFieldConstraintFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogConstraintRetryTests
{
    // Diese Fälle liefern typgültige Werte, die eine Formularbedingung verletzen. Ein Parserfehler wird gesondert geprüft, damit beide Fehlerklassen unterscheidbar bleiben.

    [Fact]
    public async Task ExecuteAsync_WhenOneOfValueOutOfSet_RejectsAndRepromptsUntilValidValue()
    {
        var constraint = CreateGermanFieldErrorConstraint(
            "colorOneOf",
            FieldId.From("favoriteColor"),
            ConstraintKind.OneOf,
            "form.oneOf.invalid",
            "Diese Farbe ist nicht zulässig.",
            ("values", JsonDocument.Parse("[\"rotes Auto\",\"blaues Auto\"]").RootElement));
        constraint.Remediation = new LocalizedText { ["de"] = "Bitte rotes Auto oder blaues Auto nennen." };
        var contract = CreateSingleConstraintStringContract("oneOfForm", "favoriteColor", "Lieblingsfarbe", constraint);

        await AssertConstraintViolationRetryAsync(
            contract,
            violatingValue: "gruenes Auto",
            validValue: "rotes Auto",
            expectedErrorCode: "form.oneOf.invalid",
            fieldId: "favoriteColor",
            fieldLabel: "Lieblingsfarbe",
            expectedStoredValue: "rotes Auto");
    }

    [Fact]
    public async Task ExecuteAsync_WhenNumericRangeValueOutOfRange_RejectsAndRepromptsUntilValidValue()
    {
        var contract = CreateGuestCountRangeContract("rangeForm");

        await AssertConstraintViolationRetryAsync(
            contract,
            violatingValue: "99",
            validValue: "5",
            expectedErrorCode: "form.range.invalid",
            fieldId: "guests",
            fieldLabel: "Personenzahl",
            expectedStoredValue: "5");
    }

    [Fact]
    public async Task ExecuteAsync_WhenNumericMaxExceeded_RejectsAndRepromptsUntilValidValue()
    {
        var contract = CreateSingleConstraintIntegerContract(
            "maxForm",
            "age",
            "Alter",
            CreateGermanFieldErrorConstraint(
                "ageMax",
                FieldId.From("age"),
                ConstraintKind.Max,
                "form.max.invalid",
                "Das Alter darf höchstens 120 sein.",
                (ConstraintPropertyNames.Max, JsonDocument.Parse("120").RootElement)));

        await AssertConstraintViolationRetryAsync(
            contract,
            violatingValue: "200",
            validValue: "30",
            expectedErrorCode: "form.max.invalid",
            fieldId: "age",
            fieldLabel: "Alter",
            expectedStoredValue: "30");
    }

    [Fact]
    public async Task ExecuteAsync_WhenMinLengthTooShort_RejectsAndRepromptsUntilValidValue()
    {
        var contract = CreateSingleConstraintStringContract(
            "minLengthForm",
            "comment",
            "Kommentar",
            CreateGermanFieldErrorConstraint(
                "commentMinLength",
                FieldId.From("comment"),
                ConstraintKind.MinLength,
                "form.minLength.invalid",
                "Der Kommentar ist zu kurz.",
                ("minLength", JsonDocument.Parse("10").RootElement)));

        await AssertConstraintViolationRetryAsync(
            contract,
            violatingValue: "kurz",
            validValue: "ausreichend langer Kommentar",
            expectedErrorCode: "form.minLength.invalid",
            fieldId: "comment",
            fieldLabel: "Kommentar",
            expectedStoredValue: "ausreichend langer Kommentar");
    }

    [Fact]
    public async Task ExecuteAsync_WhenMaxLengthExceeded_RejectsAndRepromptsUntilValidValue()
    {
        var contract = CreateSingleConstraintStringContract(
            "maxLengthForm",
            "nickname",
            "Spitzname",
            CreateGermanFieldErrorConstraint(
                "nicknameMaxLength",
                FieldId.From("nickname"),
                ConstraintKind.MaxLength,
                "form.maxLength.invalid",
                "Der Spitzname ist zu lang.",
                ("maxLength", JsonDocument.Parse("8").RootElement)));

        await AssertConstraintViolationRetryAsync(
            contract,
            violatingValue: "viel zu langer spitzname",
            validValue: "kurz",
            expectedErrorCode: "form.maxLength.invalid",
            fieldId: "nickname",
            fieldLabel: "Spitzname",
            expectedStoredValue: "kurz");
    }

    [Fact]
    public async Task ExecuteAsync_WhenPatternViolated_RejectsAndRepromptsUntilValidValue()
    {
        var contract = CreateSingleConstraintStringContract(
            "patternForm",
            "postalCode",
            "Postleitzahl",
            CreateGermanFieldErrorConstraint(
                "postalCodePattern",
                FieldId.From("postalCode"),
                ConstraintKind.Pattern,
                "form.pattern.invalid",
                "Die Postleitzahl ist ungültig.",
                ("pattern", JsonSerializer.SerializeToDocument("^[0-9]{5}$").RootElement)));

        await AssertConstraintViolationRetryAsync(
            contract,
            violatingValue: "abcde",
            validValue: "10115",
            expectedErrorCode: "form.pattern.invalid",
            fieldId: "postalCode",
            fieldLabel: "Postleitzahl",
            expectedStoredValue: "10115");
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
            CreateGermanFieldErrorConstraint(
                "quantityRange",
                FieldId.From("quantity"),
                ConstraintKind.Range,
                "form.range.invalid",
                "Die Anzahl ist ungültig.",
                ("min", JsonDocument.Parse("3").RootElement),
                ("max", JsonDocument.Parse("3").RootElement)));

        await AssertConstraintViolationRetryAsync(
            contract,
            violatingValue: "5",
            validValue: validValue,
            expectedErrorCode: "form.range.invalid",
            fieldId: "quantity",
            fieldLabel: "Anzahl",
            expectedStoredValue: "3");
    }

    private static async Task AssertConstraintViolationRetryAsync(
        FormContract contract,
        string violatingValue,
        string validValue,
        string expectedErrorCode,
        string fieldId,
        string fieldLabel,
        string expectedStoredValue)
    {
        var result = await RunSingleFieldRejectThenAcceptAsync(contract, violatingValue, validValue);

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
        Assert.Equal(expectedStoredValue, result.DialogResult.ValuesByVariableId[fieldId]);
    }
}
