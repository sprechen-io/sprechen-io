using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SpellingAccumulationScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft Abschlusswörter mit dem echten Parser und die protokollierten Entscheidungen.
/// </summary>
[Collection(nameof(SpellingAccumulationStrategyTests))]
public sealed class SpellingAccumulationTerminatorTests
{
    [Theory]
    [InlineData("Anton Berta fertig")]
    [InlineData("Anton Berta übernehmen")]
    [InlineData("Anton Berta spracheingabe")]
    public async Task LettersAndTerminatorInOneTurn_CommitTheLetters_WithRealParser(string spokenInOneBreath)
    {
        // Bei Buchstaben und Abschlusswort im selben Transkript müssen die Buchstaben
        // vor dem Abschluss ausgewertet werden. Dieser Fall verwendet den echten Parser.
        var capture = new SpellingCaptureScript((spokenInOneBreath, 90));

        var result = await RunAsync(capture, parser: CreateRealParser());

        Assert.True(result.HasCapturedTranscript, "the terminator ended the turn without committing the letters spoken with it");
        Assert.Equal("ab", result.CapturedTranscript);
    }

    [Fact]
    public async Task BareTerminator_StillFinalizesExactlyAsBefore_WithRealParser()
    {
        // Ein alleinstehendes Abschlusswort darf nicht als Buchstabenfolge zum Wert beitragen.
        var capture = new SpellingCaptureScript(("Anton", 90), ("fertig", 90));

        var result = await RunAsync(capture, parser: CreateRealParser());

        Assert.Equal("a", result.CapturedTranscript);
    }

    // Übernehmen und Spracheingabe beenden die Sammlung, ohne ihre Buchstaben zum Wert hinzuzufügen.
    [Theory]
    [InlineData("übernehmen")]
    [InlineData("spracheingabe")]
    public async Task SilentDoneEquivalent_FinalizesWithoutSpellingTheWord_WithRealParser(string equivalent)
    {
        var capture = new SpellingCaptureScript(("Anton", 90), (equivalent, 90));

        var result = await RunAsync(capture, parser: CreateRealParser());

        Assert.True(result.HasCapturedTranscript);
        Assert.Equal("a", result.CapturedTranscript);
    }

    // Buchstabieren aus wird hier als gewöhnlicher Text ausgewertet und zum Buchstabenpuffer hinzugefügt.
    [Fact]
    public async Task RemovedModeOffPhrase_IsSpelledLikeAnyWord_WithRealParser()
    {
        var capture = new SpellingCaptureScript(("Anton", 90), ("buchstabieren aus", 90), ("fertig", 90));

        var result = await RunAsync(capture, parser: CreateRealParser());

        Assert.Equal("abuchstabierenaus", result.CapturedTranscript);
    }

    // Nein ist hier kein Abschlusswort und bleibt buchstabierter Inhalt.
    [Fact]
    public async Task NoToken_StaysSpelledContent_WithRealParser()
    {
        var capture = new SpellingCaptureScript(("Anton", 90), ("nein", 90), ("fertig", 90));

        var result = await RunAsync(capture, parser: CreateRealParser());

        Assert.Equal("anein", result.CapturedTranscript);
    }

    [Fact]
    public async Task TheIncidentOf20260828_IsExplainableFromTheDecisionLines()
    {
        // Die aufgezeichneten Entscheidungen müssen Abschlussart und Pufferstand
        // für ein Transkript mit Buchstaben und Abschlusswort nachvollziehbar machen.
        var sink = new RecordingDialogDecisionSink();

        var capture = new SpellingCaptureScript(("Anton Berta fertig", 90));

        var result = await RunAsync(capture, parser: CreateRealParser(), decisionSink: sink);

        Assert.Equal("ab", result.CapturedTranscript);

        // Die Abschlussentscheidung zeigt, ob der Befehl allein oder mit weiteren Wörtern vorlag.
        var terminator = sink.Single(DialogDecisionNames.SpellingTerminator);
        Assert.Equal("false", RecordingDialogDecisionSink.Field(terminator, "isolated"));
        Assert.Equal("3", RecordingDialogDecisionSink.Field(terminator, "transcriptTokens"));

        // Der Pufferstand belegt die Anzahl der Zeichen beim Abschluss.
        var buffer = sink.Single(DialogDecisionNames.SpellingBuffer);
        Assert.Equal("2", RecordingDialogDecisionSink.Field(buffer, "characters"));
        // Die Buchstaben aus einer gemeinsamen Äußerung bilden einen Block.
        Assert.Equal("1", RecordingDialogDecisionSink.Field(buffer, "blocks"));
    }

    [Fact]
    public async Task WithoutADecisionSink_TheTurnIsUnchanged()
    {
        // Auch ohne Aufzeichnung der Entscheidungen muss derselbe erfasste Wert zurückgegeben werden.
        var capture = new SpellingCaptureScript(("Anton Berta fertig", 90));

        var result = await RunAsync(capture, parser: CreateRealParser());

        Assert.Equal("ab", result.CapturedTranscript);
    }
}
