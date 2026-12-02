using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft Buchstabierung, Vorlesen und Bestätigung mit Produktionskomponenten und
/// vorgegebenen Transkripten. Die fünfsprachigen Feldtests vergleichen ein geheimes Feld,
/// ein sensibles Feld mit abgelehnter Vorlesezustimmung und ein öffentliches Vergleichsfeld.
/// Geprüft werden übernommene Werte und Ausgabeaufrufe; weitere Fälle prüfen
/// Hinweisreihenfolge und Korrektur bei öffentlichem Vorlesen. Die Doubles messen
/// weder physische Aufnahme noch tatsächlich hörbare Wiedergabe.
/// </summary>
public sealed class SpellingSecretFieldPrivacyEndToEndTests
{
    private const string ExpectedSecretValue = "secret";

    [Fact]
    public async Task SensitiveBlock_ProductionCaptureAndWorkflow_ProceedDirectlyToNextListening()
    {
        var (result, _, _, auditoryEvents) = await SpellingCaptureTestScenario.CaptureAsync(
            "cue-session",
            PrivacyClass.Sensitive,
            "Spell the IBAN block.",
            SpeechInputAcceptanceFeedback.CueFree,
            allowReadback: false,
            ("delta echo one two", 97),
            ("done", 99));

        Assert.True(result.HasCapturedTranscript);
        Assert.Equal("de12", result.CapturedTranscript);
        Assert.Equal(
            [
                "tts:en:Spell the IBAN block.",
                $"earcon:{EarconId.FlowListening}",
                "recording:begin",
                // Kein Ack, kein Readback-Ton, aber genau eine inhaltsfreie Aufforderung, die das
                // Abschlusswort nennt.
                "tts:en:Say more letters, or done.",
                $"earcon:{EarconId.FlowListening}",
                "recording:begin"
            ],
            auditoryEvents);
    }

    [Fact]
    public async Task PublicEmail_ProductionCaptureParserAndReadback_SpeakEverySymbolBeforeNextListening()
    {
        const string expectedEmail = "marta.smith@example.co.uk";
        var (result, context, _, auditoryEvents) = await SpellingCaptureTestScenario.CaptureAsync(
            "email-cue-session",
            privacyClass: null,
            "Spell the email address.",
            SpeechInputAcceptanceFeedback.PostInterpretation,
            allowReadback: true,
            ("marta dot smith at example dot co dot uk", 97),
            ("done", 99));

        Assert.True(result.HasCapturedTranscript);
        Assert.Equal(expectedEmail, result.CapturedTranscript);
        var symbolReadback = new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance)
            .Render(expectedEmail, "en");
        Assert.Equal(3, CountOccurrences(symbolReadback, "dot"));
        Assert.Equal(1, CountOccurrences(symbolReadback, "at sign"));
        var contract = context.Contract;
        Assert.Equal(
            [
                "tts:en:Spell the email address.",
                $"earcon:{EarconId.FlowListening}",
                "recording:begin",
                $"tts:en:{symbolReadback}",
                $"tts:en:{FormSpellingEntryPrompts.GetSpellingWorkflowPrompt(new FormPromptContext(contract, "en", context.VoiceSettings.GetPolitenessLevel()), expectedEmail)}",
                $"earcon:{EarconId.FlowListening}",
                "recording:begin"
            ],
            auditoryEvents);
    }

    [Fact]
    public async Task PublicName_HighConfidenceCharacterLoss_IsReadBackAndRepairedBeforeFinalStorage()
    {
        var (result, context, interpreter, auditoryEvents) = await SpellingCaptureTestScenario.CaptureAsync(
            "marta-recovery-session",
            privacyClass: null,
            "Spell the first name.",
            SpeechInputAcceptanceFeedback.PostInterpretation,
            allowReadback: true,
            ("capital m r t", 98),
            ("clear all", 99),
            ("capital m a r t a", 99),
            ("done", 99));

        Assert.True(result.HasCapturedTranscript);
        Assert.Equal("Marta", result.CapturedTranscript);
        Assert.Equal(99, result.AggregatedConfidencePercent);
        var applyResult = await interpreter.TryApplyComposedValueAsync(result.CapturedTranscript!);
        var storedValues = await interpreter.GetValuesSnapshotAsync();
        Assert.True(applyResult.ValueCaptured);
        Assert.Equal("Marta", storedValues["name"]);

        var renderer = new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance);
        var truncatedReadback = renderer.Render("Mrt", "en");
        var repairedReadback = renderer.Render("Marta", "en");
        var contract = context.Contract;
        var politeness = context.VoiceSettings.GetPolitenessLevel();
        Assert.Equal(
            [
                "tts:en:Spell the first name.",
                $"earcon:{EarconId.FlowListening}",
                "recording:begin",
                $"tts:en:{truncatedReadback}",
                $"tts:en:{FormSpellingEntryPrompts.GetSpellingWorkflowPrompt(new FormPromptContext(contract, "en", politeness), "Mrt")}",
                $"earcon:{EarconId.FlowListening}",
                "recording:begin",
                $"tts:en:{FormSpellingRepairPrompts.GetSpellingBufferClearedPrompt(contract, "en", politeness)}",
                $"tts:en:{FormSpellingEntryPrompts.GetSpellingWorkflowPrompt(new FormPromptContext(contract, "en", politeness), string.Empty)}",
                $"earcon:{EarconId.FlowListening}",
                "recording:begin",
                $"tts:en:{repairedReadback}",
                $"tts:en:{FormSpellingEntryPrompts.GetSpellingWorkflowPrompt(new FormPromptContext(contract, "en", politeness), "Marta")}",
                $"earcon:{EarconId.FlowListening}",
                "recording:begin"
            ],
            auditoryEvents);
        Assert.DoesNotContain($"earcon:{EarconId.FlowAck}", auditoryEvents);
        Assert.DoesNotContain($"earcon:{EarconId.FlowProcessing}", auditoryEvents);
    }

    // Die Fixture des geheimen Feldes verbietet Spracheingabe. Der Interpreter darf
    // den vorbereiteten Buchstabierwert deshalb nicht übernehmen.
    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public async Task SpellingSecretField_VoiceSpellingBlockedByPolicy_SecretNeverCapturedAndNeverAudible(
        string isoCode)
    {
        var feedback = new FeedbackLog();
        var drive = await SpellingPrivacyFieldScenario.DriveAsync(isoCode, PrivacyClass.Secret, feedback);

        Assert.Null(drive.CommittedValue);

        // Weder der vollständige Testwert noch seine Buchstabierwörter dürfen in den
        // aufgezeichneten Ansagen erscheinen; auch FlowAck darf nicht angefordert werden.
        AssertSpelledValueIsNotSpoken(feedback, isoCode);

        Assert.DoesNotContain(EarconId.FlowAck, feedback.Earcons);
    }

    // Das öffentliche Vergleichsfeld muss alle erwarteten Buchstabierwörter ausgeben,
    // damit ein nie ausgeführter Renderer die Negativprüfung nicht scheinbar erfüllt.
    // FlowAck darf diese Wertausgabe nicht ersetzen.
    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public async Task SpellingPublicField_DoesSpeakTheSpelledValue_Control(string isoCode)
    {
        var feedback = new FeedbackLog();
        var drive = await SpellingPrivacyFieldScenario.DriveAsync(isoCode, privacyClass: null, feedback);

        Assert.Equal(ExpectedSecretValue, drive.CommittedValue);

        var alphabetWords = AudibleAlphabetWords(ExpectedSecretValue, isoCode);
        Assert.NotEmpty(alphabetWords);
        Assert.All(
            alphabetWords,
            word => Assert.Contains(
                feedback.SpokenLines,
                line => line.Contains(word, StringComparison.OrdinalIgnoreCase)));

        Assert.DoesNotContain(EarconId.FlowAck, feedback.Earcons);
    }

    // Bei abgelehnter Vorlesezustimmung bleibt die Übernahme des sensiblen Werts möglich.
    // Die aufgezeichneten Ansagen dürfen weder Vollwert noch Buchstabierwörter enthalten
    // und die unterdrückte Ausgabe nicht durch FlowAck ersetzen.
    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public async Task SpellingSensitiveField_SpellsSilently_ReadbackSuppressed_ConfirmationMasked(string isoCode)
    {
        var feedback = new FeedbackLog();
        var drive = await SpellingPrivacyFieldScenario.DriveAsync(
            isoCode, PrivacyClass.Sensitive, feedback, confirmReadbackOptIn: false);

        Assert.Equal(ExpectedSecretValue, drive.CommittedValue);

        AssertSpelledValueIsNotSpoken(feedback, isoCode);

        // Annahmehinweis und folgende Aufnahme liegen außerhalb dieses Helfers;
        // die geprüfte Komponente darf keinen zusätzlichen Hinweis je Zeichenblock erzeugen.
        Assert.DoesNotContain(EarconId.FlowAck, feedback.Earcons);

        // In dieser Fixture enthält die maskierte Bestätigung nach abgelehnter Zustimmung nur die Endung cret.
        Assert.Contains(
            feedback.SpokenLines,
            line => line.Contains("cret", StringComparison.OrdinalIgnoreCase));
    }

    private static void AssertSpelledValueIsNotSpoken(FeedbackLog feedback, string isoCode)
    {
        foreach (var alphabetWord in AudibleAlphabetWords(ExpectedSecretValue, isoCode))
        {
            Assert.DoesNotContain(
                feedback.SpokenLines,
                line => line.Contains(alphabetWord, StringComparison.OrdinalIgnoreCase));
        }
        Assert.DoesNotContain(
            feedback.SpokenLines,
            line => line.Contains(ExpectedSecretValue, StringComparison.OrdinalIgnoreCase));
    }

    // Das letzte Wort jedes phonetischen Abschnitts dient als Suchwert, etwa Samuel
    // aus S wie Samuel. Einzelbuchstaben und Bindewörter werden ausgelassen,
    // damit die Prüfung auf die tatsächlich werttragenden Buchstabierwörter zielt.
    private static IReadOnlyList<string> AudibleAlphabetWords(string value, string isoCode)
        => new PhoneticSpellOutRenderer(EmbeddedFormTranscriptLexiconProvider.Instance).Render(value, isoCode)
            .Split(['.', ','], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(segment => segment.Split(' ', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)[^1])
            .Where(word => word.Length >= 3)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static int CountOccurrences(string value, string token)
    {
        var count = 0;
        var offset = 0;
        while ((offset = value.IndexOf(token, offset, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            count++;
            offset += token.Length;
        }

        return count;
    }
}
