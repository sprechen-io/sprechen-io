using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogArrangementFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSingleFieldContracts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogDigitsModeTests
{
    // Die Ziffernblöcke 123 und 45 werden gesammelt; das Löschen des letzten Blocks muss den Wert 123 für die Bestätigung zurücklassen.
    // funf ist hier die normalisierte Fixtureform von fünf.
    [Fact]
    public async Task ExecuteAsync_WhenDigitsModeWithCorrection_CapturesCorrectedDigitValue()
    {
        // Sieben Aufnahmen sind vorgesehen; eine unerwartete achte würde auf weitere Eingabe warten.
        var (dialog, speechClient, tts, telemetry, _) = await ArrangeOneFieldDialogAsync(
            () => CreateDigitFriendlyInputModeContract(InputModes.Voice, InputModes.Digits),
            7,
            "befehl ziffernmodus",
            "eins zwei drei",
            "vier funf",
            "letzten Block löschen",
            "weiter",
            "übernehmen",
            "absenden");

        var result = await ExecuteEmptySessionAsync(dialog, "de", "one-field", formId: null);

        Assert.True(result.WasSubmitted);
        Assert.Equal(7, speechClient.RecordCallCount);
        Assert.Equal("123", result.ValuesByVariableId["name"]);

        Assert.Contains(tts.Calls, call => call.Text == "Ziffernmodus aktiv.");

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackInputModeChanged)
                && call.StringArguments.SequenceEqual(["name", InputModes.Voice, InputModes.Digits, TelemetryInputModeTriggers.ExplicitCommand]));

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackFieldAttempt)
                && call.StringArguments.Contains(InputModes.Digits)
                && call.StringArguments.Contains(bool.TrueString));
    }

    // Eine bevorzugte Zifferneingabe ist noch keine Zulassung. Ohne passenden Feldtyp muss der Modus unverändert bleiben und die Ablehnung auf Tastatureingabe verweisen.
    [Fact]
    public async Task ExecuteAsync_WhenDigitsCommandIsDeniedForTheFieldType_ModeStaysVoiceAndDialogContinues()
    {
        var (dialog, _, tts, telemetry, _) = await ArrangeOneFieldDialogAsync(
            () => CreateInputModeContract(InputModes.Voice, InputModes.Digits),
            10,
            "befehl ziffernmodus",
            "Max",
            "übernehmen",
            "absenden");

        var result = await ExecuteEmptySessionAsync(dialog, "de", "one-field", formId: null);

        Assert.True(result.WasSubmitted, $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.Equal("Max", result.ValuesByVariableId["name"]);

        Assert.Contains(
            tts.Calls,
            call => call.Text == "Dieser Eingabemodus ist für dieses Feld nicht verfügbar. Sie können die Tastatur nutzen.");
        Assert.DoesNotContain(tts.Calls, call => call.Text == "Ziffernmodus aktiv.");

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackConstraintViolation)
                && call.StringArguments.Contains(InputModeAdmissionErrorCodes.InputModeUnavailable));
        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackInputModeChanged)
                && call.StringArguments.Contains(InputModes.Digits));

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackFieldAttempt)
                && call.StringArguments.Contains(InputModes.Voice)
                && call.StringArguments.Contains(bool.TrueString));
    }
}
