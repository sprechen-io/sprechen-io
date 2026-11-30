using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SetAccumulationStrategyTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft zusammengesetzte Äußerungen mit dem echten Parser und sprachabhängige Übernahmebefehle.
/// </summary>
[Collection(SetAccumulationStrategyTestCollection.Name)]
public sealed class SetAccumulationStrategyParsingTests
{
    [Fact]
    public async Task MixedUtterance_OptionsAndDoneInOneTurn_SelectsAllAndCompletes_WithRealParser()
    {
        // Der echte Parser muss die Optionen übernehmen, bevor der Abschlussbefehl
        // in derselben Äußerung ausgewertet wird.
        var run = await RunAsync(
            Captures(),
            initialTranscript: "E-Mail, sms, fertig.",
            initialConfidence: 92,
            useRealParser: true);

        Assert.True(run.Result.HasCapturedTranscript);
        Assert.Equal("email|sms", run.Result.CapturedTranscript);
    }

    [Fact]
    public async Task CommaSeparatedOptions_WithoutDone_SelectBoth_WithRealParser()
    {
        // Kommas trennen mehrere Optionen innerhalb desselben Transkripts.
        var run = await RunAsync(
            Captures(("fertig", 95)),
            initialTranscript: "E-Mail, Telefon",
            initialConfidence: 90,
            useRealParser: true);

        Assert.Equal("email|phone", run.Result.CapturedTranscript);
    }

    [Fact]
    public async Task CommaLessOptionAndDone_SelectsTheRidingOptionAndCompletes_WithRealParser()
    {
        // Auch ohne Komma muss vor dem Abschlusswort stehendes SMS als Option erhalten bleiben.
        var run = await RunAsync(
            Captures(),
            initialTranscript: "Sms fertig",
            initialConfidence: 93,
            useRealParser: true);

        Assert.True(run.Result.HasCapturedTranscript);
        Assert.Equal("sms", run.Result.CapturedTranscript);
    }

    [Fact]
    public async Task CommaLessMultipleOptionsAndDone_SelectsAllAndCompletes_WithRealParser()
    {
        // Nach Entfernen des Abschlussworts müssen alle verbleibenden Wörter
        // vollständig auf die benachbarten Optionsbezeichnungen passen.
        var run = await RunAsync(
            Captures(),
            initialTranscript: "E mail sms fertig",
            initialConfidence: 90,
            useRealParser: true);

        Assert.True(run.Result.HasCapturedTranscript);
        Assert.Equal("email|sms", run.Result.CapturedTranscript);
    }

    [Fact]
    public async Task CommaLessUtteranceWithUnmatchedRemainder_SelectsNothingFromIt_WithRealParser()
    {
        // Der unbekannte Rest blabla verhindert eine teilweise Übernahme dieser Äußerung.
        // Erst der spätere gültige Wert darf zur Auswahl beitragen.
        var run = await RunAsync(
            Captures(("email", 90), ("fertig", 95)),
            initialTranscript: "Sms blabla fertig",
            initialConfidence: 90,
            useRealParser: true);

        Assert.Equal("email", run.Result.CapturedTranscript);
        run.FormTelemetry.Verify(
            t => t.TrackRepairAttempt(It.IsAny<EvaluationSession>(), "contactChannels", SetWorkflowRepairEventCodes.NoValue),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task MultiWordLabelContainingTheDoneWord_IsSelectedWhole_NotDecomposed_WithRealParser()
    {
        // Fine ist hier sowohl Abschlusswort als auch Bestandteil der Optionsbezeichnung.
        // Die vollständige Bezeichnung Fine settimana muss als Option erhalten bleiben.
        var run = await RunAsync(
            Captures(("fine", 95)),
            initialTranscript: "Fine settimana",
            initialConfidence: 90,
            useRealParser: true,
            isoCode: "it",
            options:
            [
                new FormChoiceOption("weekend", "Fine settimana"),
                new FormChoiceOption("news", "Notizie"),
            ]);

        Assert.True(run.Result.HasCapturedTranscript);
        Assert.Equal("weekend", run.Result.CapturedTranscript);
    }

    [Theory]
    [InlineData("de", "übernehmen")]
    [InlineData("en", "accept")]
    [InlineData("fr", "accepter")]
    [InlineData("es", "aceptar")]
    [InlineData("it", "accettare")]
    public void AcceptWord_InSetContext_ResolvesToAcceptSelection(string isoCode, string acceptWord)
    {
        // Die Übernahmeformulierungen müssen auch im Auswahlablauf durch die gemeinsame
        // Befehlsauswertung auf AcceptSelection abgebildet werden.
        var resolver = new SetWorkflowCommandResolver(new SetWorkflowGlobalCommandMapper());

        var resolved = resolver.TryResolve(
            SpellingWorkflowTestFactory.CreateContext(isoCode),
            acceptWord,
            out var command,
            out var isIsolated);

        Assert.True(resolved);
        Assert.Equal(SetWorkflowCommand.AcceptSelection, command);
        Assert.True(isIsolated);
    }

    [Fact]
    public async Task RidingAccept_OptionsAndAcceptInOneBreath_HarvestsThenFinalizesOnce_WithFlag()
    {
        // Optionen und Übernahmebefehl im selben Transkript werden mit dem echten Parser ausgewertet.
        // Die Optionen müssen im zurückgegebenen Wert enthalten sein.
        var run = await RunAsync(
            Captures(),
            initialTranscript: "E-Mail, sms, übernehmen.",
            initialConfidence: 92,
            useRealParser: true);

        Assert.True(run.Result.HasCapturedTranscript);
        Assert.Equal("email|sms", run.Result.CapturedTranscript);
        Assert.True(run.Result.FinalizedByExplicitAccept);
    }

    [Fact]
    public async Task CommaLessOptionAndAccept_RecoversTheRidingOption_WithRealParser()
    {
        // Auch ohne Komma werden SMS und der folgende Übernahmebefehl getrennt ausgewertet.
        var run = await RunAsync(
            Captures(),
            initialTranscript: "Sms übernehmen",
            initialConfidence: 93,
            useRealParser: true);

        Assert.True(run.Result.HasCapturedTranscript);
        Assert.Equal("sms", run.Result.CapturedTranscript);
        Assert.True(run.Result.FinalizedByExplicitAccept);
    }
}
