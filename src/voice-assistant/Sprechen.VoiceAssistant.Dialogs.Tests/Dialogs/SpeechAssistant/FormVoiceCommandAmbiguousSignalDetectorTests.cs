using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandAmbiguityTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandAmbiguousSignalDetectorTests
{
    private readonly FormVoiceCommandAmbiguousSignalDetector _detector = new();

    [Fact]
    public void TryDetect_WhenTextFieldCommandHasNoExplicitSignal_ReturnsFalse()
    {
        var context = CreateFreeTextContext();
        var interpretation = CreateAmbiguousTextInterpretation(
            parsedCommandId: GlobalCommandIds.Next,
            trimmedTranscript: "weiter",
            inputTranscript: "weiter",
            hasExplicitCommandPrefix: false);

        var detected = _detector.TryDetect(context, interpretation, out _);

        Assert.False(detected);
    }

    [Fact]
    public void TryDetect_WhenExplicitCommandPrefix_ReturnsFalse()
    {
        var context = CreateFreeTextContext();
        var interpretation = CreateAmbiguousTextInterpretation(
            parsedCommandId: GlobalCommandIds.Next,
            trimmedTranscript: "kommando weiter",
            inputTranscript: "kommando weiter",
            hasExplicitCommandPrefix: true);

        var detected = _detector.TryDetect(context, interpretation, out _);

        Assert.False(detected);
    }

    [Fact]
    public void TryDetect_WhenRepeatIsEmbeddedInput_ReturnsFalse()
    {
        var context = CreateFreeTextContext();
        var interpretation = CreateAmbiguousTextInterpretation(
            parsedCommandId: GlobalCommandIds.Repeat,
            trimmedTranscript: "meine adresse ist wiederholen strasse 1",
            inputTranscript: "meine adresse ist wiederholen strasse 1",
            hasExplicitCommandPrefix: false);

        var detected = _detector.TryDetect(context, interpretation, out _);

        Assert.False(detected);
    }
}
