using System.Text.Json;
using Sprechen.Mda.Contracts.V1.FormContracts;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogArrangementFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogSessionFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSingleFieldContracts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogTextCommandRoutingTests
{
    private const string AmbiguityPromptLeadIn = "Ich habe zwei Optionen: eins als Eingabe";

    // Verankerte Hilfe bleibt an einer Mehrdeutigkeitsfrage über den echten Router erreichbar; geprüft werden angeforderte Texte und Abschluss.
    [Fact]
    public async Task ExecuteAsync_WhenAnchoredHelpAnswersTheAmbiguousCommandQuestion_HelpSoundsAndTheFormCompletes()
    {
        var (dialog, _, tts, _, _) = await ArrangeOneFieldDialogAsync(
            () => CreateInputModeContract(InputModes.Voice, InputModes.Keyboard),
            async speechClient =>
            {
                await EnqueueUtterancesAsync(speechClient, 8);
                speechClient.Queue.EnqueueTranscript("befehl weiter", 70);
                speechClient.Queue.EnqueueTranscript("befehl hilfe");
                speechClient.Queue.EnqueueTranscript("Max", 95);
                speechClient.Queue.EnqueueTranscript("übernehmen");
                speechClient.Queue.EnqueueTranscript("absenden");
            });

        var result = await ExecuteTextFieldAsync(dialog);

        var spoken = tts.Calls.Select(call => call.Text).ToList();
        var joined = string.Join(" || ", spoken);
        Assert.True(result.WasSubmitted, $"Prompts={joined}");
        Assert.Equal("Max", result.ValuesByVariableId["name"]);

        Assert.Equal(
            1,
            spoken.Count(text => text.Contains("zwei Optionen", StringComparison.Ordinal)));
        var questionIndex = spoken.FindIndex(text => text.Contains("zwei Optionen", StringComparison.Ordinal));
        var helpIndex = spoken.FindIndex(questionIndex + 1, text => text.Contains("welche Befehle", StringComparison.Ordinal));
        Assert.True(helpIndex > questionIndex, $"help must follow the ambiguity question. Prompts={joined}");
        Assert.DoesNotContain(spoken, text => text.Contains("nicht verstanden", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExecuteAsync_WhenTextStartsWithOkayAndContainsCommandWord_ExecutesCommand()
    {
        await AssertAnchoredNextCommandBeforeValueCaptureAsync("okay weiter");
    }

    [Fact]
    public async Task ExecuteAsync_WhenTextMatchesCommandWithoutOkay_UsesValueCapture()
    {
        // Ohne Anker bleibt auch ein eingebettetes weiter Teil des vollständigen Feldwerts.
        var (dialog, _, _, _, telemetryLogger) = await ArrangeOneFieldDialogWithLoggedTelemetryAsync(
            CreateRequiredOneFieldContract,
            3,
            "ich gehe weiter nach hause",
            "übernehmen",
            "absenden");

        var result = await ExecuteTextFieldAsync(dialog);

        Assert.True(result.WasSubmitted);
        Assert.Equal("ich gehe weiter nach hause", result.ValuesByVariableId["name"]);

        Assert.DoesNotContain(
            telemetryLogger.Entries,
            entry => string.Equals(entry.Values["event"] as string, "intent_recognized", StringComparison.Ordinal)
                && (entry.Values["data"] as string)?.Contains("\"submit\"", StringComparison.Ordinal) != true);

        var valueChangeEntries = telemetryLogger.Entries
            .Where(entry => string.Equals(entry.Values["event"] as string, "value_change", StringComparison.Ordinal))
            .ToArray();
        Assert.Single(valueChangeEntries);
    }

    [Fact]
    public async Task ExecuteAsync_WhenTextCommandHasExplicitPrefix_PrefersCommandBeforeValueCapture()
    {
        await AssertAnchoredNextCommandBeforeValueCaptureAsync("befehl weiter");
    }

    // Eine unverankerte Hilfephrase im Freitext bleibt vollständig Inhalt; sie darf keine Kommandoauswahlfrage oder Hilfe auslösen.
    [Fact]
    public async Task ExecuteAsync_WhenCommandWordEmbeddedInFreeText_CapturesAsContentWithoutRueckfrageOrCommand()
    {
        var (dialog, _, tts, telemetry, _) = await ArrangeOneFieldDialogAsync(
            CreateOneFieldContract,
            3,
            "ich brauche Hilfe",
            "übernehmen",
            "absenden");

        var result = await ExecuteTextFieldAsync(dialog);

        Assert.True(result.WasSubmitted);
        Assert.Equal("ich brauche Hilfe", result.ValuesByVariableId["name"]);

        Assert.DoesNotContain(tts.Calls, call => call.Text.StartsWith(AmbiguityPromptLeadIn, StringComparison.Ordinal));

        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackGlobalCommand)
                && call.StringArguments.Contains(GlobalCommandIds.Help));

        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackAmbiguityResolved)
                && call.StringArguments.Contains(CommandSignalClass.Ambiguous));
    }

    // Mit Aktivierungswort-Anker wird Hilfe unmittelbar als Kommando behandelt und nicht als Feldwert gespeichert.
    [Fact]
    public async Task ExecuteAsync_WhenAnchoredReadOnlyCommandInTextField_ExecutesCommandWithoutAmbiguity()
    {
        var (dialog, _, tts, telemetry, _) = await ArrangeOneFieldDialogAsync(
            CreateOneFieldContract,
            4,
            "Okay Hilfe",
            "Max",
            "übernehmen",
            "absenden");

        var result = await ExecuteTextFieldAsync(dialog);

        Assert.True(result.WasSubmitted);
        Assert.Equal("Max", result.ValuesByVariableId["name"]);
        Assert.DoesNotContain(tts.Calls, call => call.Text.StartsWith(AmbiguityPromptLeadIn, StringComparison.Ordinal));
        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackAmbiguityResolved)
                && call.StringArguments.Contains(CommandSignalClass.Ambiguous));
        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackGlobalCommand)
                && call.StringArguments.Contains(GlobalCommandIds.Help));
    }

    // Eine unverankerte Orientierungsphrase bleibt Freitext; sie löst weder Rückfrage noch Orientierungsbefehl aus.
    [Fact]
    public async Task ExecuteAsync_WhenEmbeddedDiscoveryPhrasingInTextField_CapturesAsContentWithoutRueckfrage()
    {
        var (dialog, _, tts, telemetry, _) = await ArrangeOneFieldDialogAsync(
            CreateOneFieldContract,
            3,
            "ich frage mich was gibt es noch",
            "übernehmen",
            "absenden");

        var result = await ExecuteTextFieldAsync(dialog);

        Assert.True(result.WasSubmitted);
        Assert.Equal("ich frage mich was gibt es noch", result.ValuesByVariableId["name"]);

        Assert.DoesNotContain(tts.Calls, call => call.Text.StartsWith(AmbiguityPromptLeadIn, StringComparison.Ordinal));

        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackGlobalCommand)
                && call.StringArguments.Contains(GlobalCommandIds.FieldList));

        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackAmbiguityResolved)
                && call.StringArguments.Contains(CommandSignalClass.Ambiguous));
    }

    // eingabe ist kein besonderes Präfix und bleibt zusammen mit dem folgenden Kommandowort im Feldwert.
    [Fact]
    public async Task ExecuteAsync_WhenFormerInputPrefixWordPrecedesCommandWord_CapturesVerbatimAndSuppressesCommand()
    {
        var (dialog, _, tts, telemetry, _) = await ArrangeOneFieldDialogAsync(
            CreateOneFieldContract,
            3,
            "eingabe Hilfe",
            "übernehmen",
            "absenden");

        var result = await ExecuteTextFieldAsync(dialog);

        Assert.True(result.WasSubmitted);
        Assert.Equal("eingabe Hilfe", result.ValuesByVariableId["name"], ignoreCase: true);

        Assert.DoesNotContain(tts.Calls, call => call.Text.StartsWith(AmbiguityPromptLeadIn, StringComparison.Ordinal));
        Assert.DoesNotContain(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackGlobalCommand)
                && !call.StringArguments.Contains("submit"));

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackFieldAttempt)
                && call.StringArguments.Contains("name")
                && call.StringArguments.Contains(bool.TrueString));
    }

    // Das ausdrückliche Präfix Befehl macht Hilfe zum Kommando; erst der anschließend genannte echte Wert darf übernommen werden.
    [Fact]
    public async Task ExecuteAsync_WhenExplicitCommandPrefixPrecedesCommandWord_ExecutesCommandAndDoesNotApplyValue()
    {
        var (dialog, _, _, telemetry, _) = await ArrangeOneFieldDialogAsync(
            CreateOneFieldContract,
            4,
            "befehl hilfe",
            "Max",
            "übernehmen",
            "absenden");

        var result = await ExecuteTextFieldAsync(dialog);

        Assert.True(result.WasSubmitted);
        Assert.Equal("Max", result.ValuesByVariableId["name"]);

        Assert.Contains(
            telemetry.Calls,
            call => call.Method == nameof(RecordingEvaluationTelemetry.TrackGlobalCommand)
                && call.StringArguments.Contains(GlobalCommandIds.Help));

        var successfulFieldAttempts = telemetry.Calls
            .Where(call => call.Method == nameof(RecordingEvaluationTelemetry.TrackFieldAttempt)
                && call.StringArguments.Contains(bool.TrueString))
            .ToArray();
        Assert.Single(successfulFieldAttempts);
    }

    private static async Task AssertAnchoredNextCommandBeforeValueCaptureAsync(string commandTranscript)
    {
        var (dialog, _, _, _, telemetryLogger) = await ArrangeOneFieldDialogWithLoggedTelemetryAsync(
            CreateRequiredOneFieldContract,
            4,
            commandTranscript,
            "Max",
            "übernehmen",
            "absenden");

        var result = await ExecuteTextFieldAsync(dialog);

        Assert.True(result.WasSubmitted);
        Assert.Equal("Max", result.ValuesByVariableId["name"]);

        var intentEntry = Assert.Single(
            telemetryLogger.Entries,
            entry => string.Equals(entry.Values["event"] as string, "intent_recognized", StringComparison.Ordinal)
                && (entry.Values["data"] as string)?.Contains("\"next\"", StringComparison.Ordinal) == true);
        var intentData = Assert.IsType<string>(intentEntry.Values["data"]);
        using var intentJson = JsonDocument.Parse(intentData);
        Assert.Equal("next", intentJson.RootElement.GetProperty("intent").GetString());

        var valueChangeEntries = telemetryLogger.Entries
            .Where(entry => string.Equals(entry.Values["event"] as string, "value_change", StringComparison.Ordinal))
            .ToArray();
        Assert.Single(valueChangeEntries);
    }

    private static Task<VoiceCommandDialogResult> ExecuteTextFieldAsync(FormVoiceCommandDialog dialog)
        => ExecuteEmptySessionAsync(dialog, "de", "one-field", formId: null);
}
