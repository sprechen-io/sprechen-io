using Microsoft.Extensions.Logging.Abstractions;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class SelectionDialogRecoverableSpeechFailureMapperTests
{
    [Fact]
    public void RecoverableSpeechFailureMapper_WhenCaptureIsInterrupted_ReturnsStableFailureCode()
    {
        var mapper = new SelectionDialogRecoverableSpeechFailureMapper(
            NullLogger<SelectionDialogRecoverableSpeechFailureMapper>.Instance);

        var result = mapper.Map(new OperationCanceledException("Capture was interrupted."));

        Assert.Null(result.Transcript);
        Assert.Null(result.SttConfidencePercent);
        Assert.Equal("SPEECH_CAPTURE_INTERRUPTED", result.FailureCode);
        Assert.True(result.Recoverable);
        Assert.False(result.RecognizedAsEmpty);
    }
}
