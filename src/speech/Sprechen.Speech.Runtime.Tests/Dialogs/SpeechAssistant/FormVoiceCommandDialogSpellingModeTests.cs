using System.Collections.Immutable;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Telemetry;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogTelemetryFixture;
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
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateInputModeContract(InputModes.Voice, InputModes.Spelling));
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 6);
        speechClient.EnqueueTranscript("befehl buchstabieren an");
        speechClient.EnqueueTranscript("a wie anton b wie berta drei");
        // Das erste leere Erkennungsergebnis lässt die Zeichensammlung offen und fragt nach; erst das zweite aufeinanderfolgende leere Ergebnis schließt sie ab.
        speechClient.EnqueueTranscript(string.Empty);
        speechClient.EnqueueTranscript(string.Empty);
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var result = await dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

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
        var messageBus = new SynchronousClientMessageBus();
        var speechClient = new QueuedSpeechInputClient();
        var tts = new RecordingTextToSpeechPlayer();
        var mdaCatalog = new FixedFormsCatalogDataClient(CreateOneFieldDefinitions());
        var mdaFormContracts = new FixedMdaFormContractDataClient(CreateCaseSensitiveNameContract());
        var telemetryLogger = new StructuredCapturingLogger<EvaluationTelemetry>();
        var telemetry = new RecordingEvaluationTelemetry(CreateTelemetry(
            telemetryLogger));

        await EnqueueUtterancesAsync(speechClient, 6);
        speechClient.EnqueueTranscript("befehl buchstabieren an");
        speechClient.EnqueueTranscript("großes m wie martha a wie anton r wie richard t wie theodor a wie anton");
        speechClient.EnqueueTranscript(string.Empty);
        speechClient.EnqueueTranscript(string.Empty);
        speechClient.EnqueueTranscript("übernehmen");
        speechClient.EnqueueTranscript("absenden");

        var dialog = CreateDialog(messageBus.Signals, speechClient, tts, mdaCatalog, mdaFormContracts, telemetry);

        var executionTask = dialog.ExecuteAsync(
            "de",
            "one-field",
            formId: null,
            SpeechAssistantApplicationSessionState.Empty,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
            CancellationToken.None);

        var completedTask = await Task.WhenAny(executionTask, Task.Delay(DialogExecutionTimeout));
        if (!ReferenceEquals(executionTask, completedTask))
        {
            var prompts = string.Join(" || ", tts.Calls.Select(call => call.Text));
            throw new Xunit.Sdk.XunitException(
                $"Uppercase-spelling pattern-gate dialog timed out. RecordCallCount={speechClient.RecordCallCount}, Prompts={prompts}");
        }

        var result = await executionTask;

        Assert.True(result.WasSubmitted, $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.Equal("Marta", result.ValuesByVariableId["name"]);

        Assert.Contains(
            tts.Calls,
            call => call.Text.Contains("großes M wie Martha", StringComparison.Ordinal));
    }
}
