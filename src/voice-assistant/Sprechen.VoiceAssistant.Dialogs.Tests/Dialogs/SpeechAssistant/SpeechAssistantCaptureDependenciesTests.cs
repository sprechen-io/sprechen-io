using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class SpeechAssistantCaptureDependenciesTests
{
    [Fact]
    public void WrapsRecognitionClientInDefaultWorker_WhenNoneProvided()
    {
        var capture = new SpeechAssistantCaptureDependencies(
            Mock.Of<ISpeechCaptureClient>(),
            Mock.Of<ISpeechRecognitionClient>(),
            Mock.Of<ISpeechCaptureRecordingIndicator>());

        Assert.NotNull(capture.SpeechRecognitionWorker);
    }

    [Fact]
    public void UsesProvidedWorker_WhenSupplied()
    {
        var worker = new SpeechRecognitionWorker(Mock.Of<ISpeechRecognitionClient>());

        var capture = new SpeechAssistantCaptureDependencies(
            Mock.Of<ISpeechCaptureClient>(),
            Mock.Of<ISpeechRecognitionClient>(),
            Mock.Of<ISpeechCaptureRecordingIndicator>(),
            worker);

        Assert.Same(worker, capture.SpeechRecognitionWorker);
    }

    [Fact]
    public void RoundTripsRequiredCollaborators()
    {
        var captureClient = Mock.Of<ISpeechCaptureClient>();
        var recognitionClient = Mock.Of<ISpeechRecognitionClient>();
        var recordingIndicator = Mock.Of<ISpeechCaptureRecordingIndicator>();

        var capture = new SpeechAssistantCaptureDependencies(captureClient, recognitionClient, recordingIndicator);

        Assert.Same(captureClient, capture.SpeechCaptureClient);
        Assert.Same(recognitionClient, capture.SpeechRecognitionClient);
        Assert.Same(recordingIndicator, capture.SpeechCaptureRecordingIndicator);
    }

    [Fact]
    public void RequiredCollaborators_NullThrows()
    {
        var captureClient = Mock.Of<ISpeechCaptureClient>();
        var recognitionClient = Mock.Of<ISpeechRecognitionClient>();
        var recordingIndicator = Mock.Of<ISpeechCaptureRecordingIndicator>();

        Assert.Throws<ArgumentNullException>(() => new SpeechAssistantCaptureDependencies(null!, recognitionClient, recordingIndicator));
        Assert.Throws<ArgumentNullException>(() => new SpeechAssistantCaptureDependencies(captureClient, null!, recordingIndicator));
        Assert.Throws<ArgumentNullException>(() => new SpeechAssistantCaptureDependencies(captureClient, recognitionClient, null!));
    }
}
