using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogArrangementFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogExecutionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSingleFieldContracts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogSpellingModeTests
{
    // Die Bedingung ^Marta$ verlangt genaue Großschreibung. Der Test gibt sie beim Buchstabieren ausdrücklich vor.
    private static FormContract CreateCaseSensitiveNameContract()
    {
        var contract = CreateInputModeContract(InputModes.Voice, InputModes.Spelling);
        contract.Constraints =
        [
            new ConstraintDefinition
            {
                ConstraintId = "namePattern",
                Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = FieldId.From("name") },
                Severity = ConstraintSeverity.Error,
                Code = "form.pattern.invalid",
                Message = new LocalizedText { ["de"] = "Der Name ist ungültig." },
                Kind = ConstraintKind.Pattern,
                AdditionalProperties = new Dictionary<string, JsonElement>
                {
                    ["pattern"] = JsonSerializer.SerializeToDocument("^Marta$").RootElement
                }
            }
        ];
        return contract;
    }

    // Moduswechsel, Buchstabierung und Wertbestätigung laufen gemeinsam; ab3 muss als Buchstabierergebnis samt Moduswechsel erfasst werden.
    [Fact]
    public async Task ExecuteAsync_WhenSpellingModeSwitchedOnThenSpelled_CapturesCanonicalSpellingValue()
    {
        var (dialog, _, tts, telemetry, _) = await ArrangeSpellingDialogAsync(
            () => CreateInputModeContract(InputModes.Voice, InputModes.Spelling),
            "a wie anton b wie berta drei");

        var result = await ExecuteEmptySessionAsync(dialog, "de", "one-field", formId: null);

        Assert.True(result.WasSubmitted);
        Assert.Equal("ab3", result.ValuesByVariableId["name"]);

        Assert.Contains(tts.Calls, call => call.Text.StartsWith("Buchstabiermodus aktiv.", StringComparison.Ordinal));

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackInputModeChanged)
                && call.StringArguments.SequenceEqual(["name", InputModes.Voice, InputModes.Spelling, TelemetryInputModeTriggers.ExplicitCommand]));

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackFieldAttempt)
                && call.StringArguments.Contains(InputModes.Spelling)
                && call.StringArguments.Contains(bool.TrueString));
    }

    // Der Buchstabierablauf bildet Marta mit großem M. Die angeforderte phonetische Rückmeldung muss diese Großschreibung benennen.
    [Fact]
    public async Task ExecuteAsync_WhenUppercaseSpelled_PassesCaseSensitivePatternGate()
    {
        var (dialog, speechClient, tts, _, _) = await ArrangeSpellingDialogAsync(
            CreateCaseSensitiveNameContract,
            "großes m wie martha a wie anton r wie richard t wie theodor a wie anton");

        var result = await RunDialogWithTimeoutAsync(dialog, "one-field", formId: null, tts, prompts =>
            $"Uppercase-spelling pattern-gate dialog timed out. RecordCallCount={speechClient.RecordCallCount}, Prompts={prompts}");

        Assert.True(result.WasSubmitted, $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.Equal("Marta", result.ValuesByVariableId["name"]);

        Assert.Contains(
            tts.Calls,
            call => call.Text.Contains("großes M wie Martha", StringComparison.Ordinal));
    }

    private static Task<DialogArrangement<QueuedSpeechInputClient, RecordingEvaluationTelemetry>> ArrangeSpellingDialogAsync(
        Func<FormContract> createContract,
        string spellingTranscript)
        // Das erste leere Erkennungsergebnis lässt die Zeichensammlung offen und fragt nach; erst das zweite aufeinanderfolgende leere Ergebnis schließt sie ab.
        => ArrangeOneFieldDialogAsync(
            createContract,
            "befehl buchstabieren an",
            spellingTranscript,
            string.Empty,
            string.Empty,
            "übernehmen",
            "absenden");
}
