using System.Collections.Immutable;
using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft die Übergabe einer leeren optionalen Mehrfachauswahl und eines ausgewählten Codes an die nachfolgende Wertverarbeitung.
/// Die Konfidenz stammt nur aus Beiträgen zur fertigen Auswahl.
/// </summary>
public sealed class FormVoiceCommandSetTranscriptBranchTests
{
    private static readonly ImmutableArray<FormChoiceOption> ContactOptions =
    [
        new FormChoiceOption("email", "E-Mail"),
        new FormChoiceOption("phone", "Telefon"),
    ];

    [Fact]
    public async Task OptionalSet_DoneOnEmpty_ContinuesIntoApplyWithTheCanonicalEmptySet()
    {
        // Bei Mindestanzahl null darf „fertig“ ohne Auswahl eine kanonische leere Menge zurückgeben.
        var result = await RunBranchAsync(
            minSelected: 0,
            initialTranscript: "fertig",
            followUpCaptures: new Queue<(string? Transcript, int? Confidence)>());

        Assert.NotNull(result);
        Assert.False(result!.HasFinalResult);
        Assert.Equal(string.Empty, result.RequiredTranscriptForApply);
    }

    [Fact]
    public async Task RequiredSet_DoneOnEmpty_RefusesAndOnlyContinuesAfterASelection()
    {
        // Bei Mindestanzahl eins endet das Sammeln erst nach Auswahl einer Option.
        var result = await RunBranchAsync(
            minSelected: 1,
            initialTranscript: "fertig",
            followUpCaptures: new Queue<(string? Transcript, int? Confidence)>([("email", 90), ("fertig", 95)]));

        Assert.NotNull(result);
        Assert.False(result!.HasFinalResult);
        Assert.Equal("email", result.RequiredTranscriptForApply);
    }

    // Ein verworfener Beitrag oder reiner Befehl darf keine Konfidenz für den späteren Feldwert liefern.
    // Fehlt den eigentlichen Auswahlbeiträgen die Konfidenz, bleibt das Gesamtergebnis unbekannt.
    [Theory]
    [InlineData("murmur")]      // Verworfener erster Beitrag ohne erkannte Option.
    [InlineData("wiederholen")] // Erster Beitrag ist nur ein Wiederholungsbefehl.
    public async Task NonContributingInitialTurn_WithConfidence_CarriesUnknownConfidenceToTheApplyGate(string initialTranscript)
    {
        var result = await RunBranchAsync(
            minSelected: 1,
            initialTranscript: initialTranscript,
            followUpCaptures: new Queue<(string? Transcript, int? Confidence)>([("email", null), ("fertig", null)]));

        Assert.NotNull(result);
        Assert.False(result!.HasFinalResult);
        Assert.Equal("email", result.RequiredTranscriptForApply);
        Assert.Null(result.SttConfidencePercent);
    }

    private static async Task<FormVoiceCommandFieldOrchestrationResult?> RunBranchAsync(
        int? minSelected,
        string initialTranscript,
        Queue<(string? Transcript, int? Confidence)> followUpCaptures)
    {
        var formTelemetry = new Mock<IEvaluationFormTelemetry>(MockBehavior.Loose);

        var parser = SetTranscriptCaptureTestSetup.CreateChoiceParser(ContactOptions);
        var speech = SetTranscriptCaptureTestSetup.CreateSpeech((_, onStartListening, _) =>
        {
            onStartListening();
            var (transcript, confidence) = followUpCaptures.Dequeue();
            return transcript is null
                ? Task.FromException<SpeechCaptureResult>(new NoSpeechDetectedException())
                : Task.FromResult(new SpeechCaptureResult(transcript, confidence));
        });

        var branch = new FormVoiceCommandSetTranscriptBranch(
            AccumulationWorkflowServiceTestFactory.CreateSet(formTelemetry.Object, speech.Object, parser));

        var turnContext = FormVoiceCommandFieldTranscriptBranchTestTurn.CreateAccumulationTurn(
            "de",
            () => SetTranscriptCaptureTestSetup.CreateSetField(minSelected, ContactOptions));

        var interpretation = FormVoiceCommandFieldTranscriptBranchTestTurn.CreateUnparsedInterpretation(
            initialTranscript,
            isTextField: false,
            isDigitsMode: false,
            isSpellingMode: false);

        return await branch.TryHandleAsync(
            turnContext,
            interpretation,
            sttConfidencePercent: 95,
            CancellationToken.None);
    }
}
