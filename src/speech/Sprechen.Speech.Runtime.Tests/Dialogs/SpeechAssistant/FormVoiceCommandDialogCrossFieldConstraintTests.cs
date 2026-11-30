using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogArrangementFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogExecutionFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogCrossFieldConstraintTests
{
    [Fact]
    public async Task ExecuteAsync_WhenCrossFieldCompareVariablesViolated_RejectsAndRepromptsFocusedField()
    {
        var contract = FormVoiceCommandDialogDateOrderContract.Create();

        // Ein Enddatum vor dem Beginn verletzt die feldübergreifende Bedingung; die Korrektur muss nur das Endfeld erneut abfragen.
        var (dialog, _, tts, telemetry, _) = await ArrangeContractDialogAsync(
            contract,
            recordingCount: 7,
            "2026-04-10",
            "übernehmen",
            "2026-04-01",
            "2026-04-20",
            "übernehmen",
            "absenden");

        var result = await RunDialogWithTimeoutAsync(
            dialog,
            contract,
            tts,
            prompts => $"Cross-field dialog timed out. Prompts={prompts}");

        Assert.True(result.WasSubmitted);
        Assert.Equal("2026-04-20", result.ValuesByVariableId["endDate"]);

        var violationCall = Assert.Single(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackConstraintViolation)
                && call.StringArguments.Contains("form.dateOrder"));
        Assert.Contains("endDateField", violationCall.StringArguments);

        // Die Feldbezeichnung steht in der Orientierungszeile bei heißt Enddatum, nicht am Anfang der Ansage.
        var endDatePrompts = tts.Calls
            .Where(call => call.Text.Contains("heißt Enddatum.", StringComparison.Ordinal))
            .ToArray();
        Assert.True(
            endDatePrompts.Length >= 2,
            $"Expected the end-date field to be re-prompted after the cross-field violation. Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
    }
}
