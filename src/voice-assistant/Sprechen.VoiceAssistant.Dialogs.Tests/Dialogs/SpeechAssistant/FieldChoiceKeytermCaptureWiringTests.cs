using System.Collections.Immutable;
using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft die Übergabe vorgegebener Optionsnamen als Erkennungshinweise an den Sprachdienst-Mock.
/// Ein Freitextfeld ohne Optionen liefert keine solchen Hinweise.
/// </summary>
[Collection(nameof(FieldChoiceKeytermCaptureWiringTests))]
public sealed class FieldChoiceKeytermCaptureWiringTests
{
    [Theory]
    [InlineData("Blau", "Rot", "Grün")]     // de
    [InlineData("Blue", "Red", "Green")]    // en
    [InlineData("Bleu", "Rouge", "Vert")]   // fr
    [InlineData("Azul", "Rojo", "Verde")]   // es
    [InlineData("Blu", "Rosso", "Verde")]   // it
    public async Task CaptureAsync_EnumField_FeedsOptionDisplayNamesAsKeyterms(
        string first, string second, string third)
    {
        SpeechKeyterms? capturedKeyterms = null;
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        FieldTranscriptCaptureSpeech.RespondWith(
            speechService, first, null,
            (_, keyterms) => capturedKeyterms = keyterms);

        var options = ImmutableArray.Create(
            new FormChoiceOption("c1", first),
            new FormChoiceOption("c2", second),
            new FormChoiceOption("c3", third));
        var (capture, turnContext) = FieldCaptureScenarioFixture.CreateCapture(
            speechService.Object, ValueTypeKinds.Enum, options);

        var result = await capture.CaptureAsync(turnContext, InputMode.Voice, CancellationToken.None);

        // Die Optionsnamen werden unverändert an den Erfassungsaufruf übergeben.
        Assert.Equal(first, result.RequiredTranscript);
        Assert.NotNull(capturedKeyterms);
        Assert.Equal(new[] { first, second, third }, capturedKeyterms!.Terms);
        // Die feldbezogenen Hinweise ergänzen das serverseitige Grundvokabular.
        Assert.Equal(KeytermComposition.WithServerBase, capturedKeyterms.Composition);
    }

    [Fact]
    public async Task CaptureAsync_FreeTextField_FeedsNoKeyterms()
    {
        // Das Freitextfeld hat keine Optionen und darf deshalb keine feldbezogenen Erkennungshinweise liefern.
        SpeechKeyterms? capturedKeyterms = null;
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        FieldTranscriptCaptureSpeech.RespondWith(
            speechService, "max mustermann", null,
            (_, keyterms) => capturedKeyterms = keyterms);

        var (capture, turnContext) = FieldCaptureScenarioFixture.CreateCapture(
            speechService.Object, ValueTypeKinds.String, options: []);

        var result = await capture.CaptureAsync(turnContext, InputMode.Voice, CancellationToken.None);

        Assert.Equal("max mustermann", result.RequiredTranscript);
        Assert.Null(capturedKeyterms);
        speechService.Verify(
            s => s.CaptureTranscriptAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<FormVoiceCommandCaptureSettings>(),
                It.IsAny<Action>(),
                It.IsAny<SpeechCaptureTelemetryContext?>(),
                It.IsAny<RecognitionProfile>(),
                It.IsAny<SpeechKeyterms?>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
