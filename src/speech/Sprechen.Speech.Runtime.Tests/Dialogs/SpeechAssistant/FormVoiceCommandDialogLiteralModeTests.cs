using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogArrangementFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSingleFieldContracts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogLiteralModeTests
{
    // Im wörtlichen Modus bleibt unverankertes weiter Feldinhalt und darf weder ein Kommando noch eine Ablehnungsansage auslösen.
    // Nur vier Aufnahmen sind bereitgestellt: Moduswechsel, Wert, Bestätigung und Absenden. Eine unerwartete weitere Aufnahme würde auf Eingabe warten.
    [Fact]
    public async Task ExecuteAsync_WhenLiteralModeActive_CapturesCommandWordAsValueUntilLiteralOff()
    {
        var (dialog, speechClient, tts, telemetry, _) = await ArrangeOneFieldDialogAsync(
            () => CreateInputModeContract(InputModes.Voice, InputModes.Literal),
            4,
            "befehl wörtlich an",
            "weiter",
            "übernehmen",
            "absenden");

        var result = await ExecuteEmptySessionAsync(dialog, "de", "one-field", formId: null);

        Assert.True(result.WasSubmitted);
        Assert.Equal(4, speechClient.RecordCallCount);

        Assert.Equal("weiter", result.ValuesByVariableId["name"], ignoreCase: true);

        Assert.DoesNotContain(tts.Calls, call => call.Text.Contains("Wörtlichmodus", StringComparison.Ordinal) && call.Text.Contains("blockiert", StringComparison.Ordinal));

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackInputModeChanged)
                && call.StringArguments.SequenceEqual(["name", InputModes.Voice, InputModes.Literal, TelemetryInputModeTriggers.ExplicitCommand]));

        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackGlobalCommand)
                && call.StringArguments.Contains(GlobalCommandIds.Next));

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackFieldAttempt)
                && call.StringArguments.Contains("name")
                && call.StringArguments.Contains(bool.TrueString));
    }

    // Wörtliche Eingabe ohne Anker bleibt vollständig erhalten, auch wenn sie eingabe enthält. Verankerte Kommandos werden gesondert geprüft.
    [Theory]
    [InlineData("weiter", "weiter")]
    [InlineData("eingabe weiter", "eingabe weiter")]
    public async Task ExecuteAsync_WhenLiteralModeActive_CapturesUtteranceAsValue(
        string spokenUtterance,
        string expectedStoredValue)
    {
        var (dialog, speechClient, _, telemetry, _) = await ArrangeOneFieldDialogAsync(
            () => CreateInputModeContract(InputModes.Voice, InputModes.Literal),
            4,
            "befehl wörtlich an",
            spokenUtterance,
            "übernehmen",
            "absenden");

        var result = await ExecuteEmptySessionAsync(dialog, "de", "one-field", formId: null);

        Assert.True(result.WasSubmitted);
        Assert.Equal(4, speechClient.RecordCallCount);
        Assert.Equal(expectedStoredValue, result.ValuesByVariableId["name"], ignoreCase: true);

        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackGlobalCommand)
                && call.StringArguments.Contains(GlobalCommandIds.Next));
    }

    // Auch im wörtlichen Modus führen Okay oder befehl vor weiter zum Kommando statt zur Wertübernahme.
    [Theory]
    [InlineData("okay weiter")]
    [InlineData("befehl weiter")]
    public async Task ExecuteAsync_WhenLiteralModeActive_AnchoredOrPrefixedCommandExecutesInsteadOfCapture(
        string commandUtterance)
    {
        var (dialog, speechClient, _, telemetry, _) = await ArrangeOneFieldDialogAsync(
            () => CreateInputModeContract(InputModes.Voice, InputModes.Literal),
            3,
            "befehl wörtlich an",
            commandUtterance,
            "absenden");

        var result = await ExecuteEmptySessionAsync(dialog, "de", "one-field", formId: null);

        Assert.True(result.WasSubmitted);
        Assert.Equal(2, speechClient.RecordCallCount);

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackGlobalCommand)
                && call.StringArguments.Contains(GlobalCommandIds.Next));

        Assert.False(
            result.ValuesByVariableId.TryGetValue("name", out var stored)
                && stored.Contains("weiter", StringComparison.OrdinalIgnoreCase),
            $"The anchored command must not be captured as the literal field value; stored='{stored}'.");
    }

    // Ein ausdrücklich verankerter Ausstieg beendet den wörtlichen Modus. Anschließend wird der normale Sprachwert Max übernommen.
    [Theory]
    [InlineData("befehl wörtlich aus")]
    [InlineData("befehl literal aus")]
    public async Task ExecuteAsync_WhenLiteralModeActive_LiteralOffExitsAndRestoresCommandBehavior(
        string exitUtterance)
    {
        var (dialog, speechClient, _, telemetry, _) = await ArrangeOneFieldDialogAsync(
            () => CreateInputModeContract(InputModes.Voice, InputModes.Literal),
            5,
            "befehl wörtlich an",
            exitUtterance,
            "Max",
            "übernehmen",
            "absenden");

        var result = await ExecuteEmptySessionAsync(dialog, "de", "one-field", formId: null);

        Assert.True(result.WasSubmitted);
        Assert.Equal(5, speechClient.RecordCallCount);

        Assert.Equal("Max", result.ValuesByVariableId["name"]);

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackInputModeChanged)
                && call.StringArguments.SequenceEqual(["name", InputModes.Voice, InputModes.Literal, TelemetryInputModeTriggers.ExplicitCommand]));
        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackInputModeChanged)
                && call.StringArguments.SequenceEqual(["name", InputModes.Literal, InputModes.Voice, TelemetryInputModeTriggers.ExplicitCommand]));
    }
}
