using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogExecutionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogArrangementFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSingleFieldConstraintFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogValidationOutcomeTests
{
    // Ein nicht als Ganzzahl lesbarer Wert muss unrecognized_input auslösen; eine Bereichsverletzung darf dafür nicht gemeldet werden.
    [Fact]
    public async Task ExecuteAsync_WhenUnparseableNumber_RepromptsViaUnrecognizedInput_NotConstraintViolation()
    {
        var contract = CreateGuestCountRangeContract("parserNegativeForm");

        var (dialog, _, tts, telemetry, _) = await ArrangeContractDialogAsync(
            contract, 7, "keine Zahl", "5", "übernehmen", "absenden");

        var result = await RunDialogWithTimeoutAsync(
            dialog,
            contract,
            tts,
            prompts => $"Parser-negative dialog timed out. Prompts={prompts}");

        Assert.True(result.WasSubmitted);
        Assert.Equal("5", result.ValuesByVariableId["guests"]);

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackRepairAttempt)
                && call.StringArguments.Contains(FormVoiceCommandFieldErrorCodes.UnrecognizedInput));
        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackConstraintViolation)
                && call.StringArguments.Contains("form.range.invalid"));
    }

    // Dieselbe Bereichsbedingung weist nicht jede Eingabe zurück.
    [Fact]
    public async Task ExecuteAsync_WhenNumericValueInRange_AcceptsWithoutConstraintViolation()
    {
        var contract = CreateGuestCountRangeContract("rangeControlForm");

        var (dialog, _, _, telemetry, _) = await ArrangeContractDialogAsync(
            contract, 5, "5", "übernehmen", "absenden");

        var result = await ExecuteEmptySessionAsync(dialog, "de", contract.ApplicationId, formId: contract.FormId);

        Assert.True(result.WasSubmitted);
        Assert.Equal("5", result.ValuesByVariableId["guests"]);
        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackConstraintViolation)
                && call.StringArguments.Contains("form.range.invalid"));
    }
}
