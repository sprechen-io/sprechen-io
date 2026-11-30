using Moq;

namespace Sprechen.Voice.App.Tests.Components;

[Collection(nameof(VoiceAssistantTests))]
public sealed class VoiceAssistantStudyIdentityTests : VoiceAssistantRouteTestContext
{
    [Fact]
    public void OnInitialized_WithUmfrageTokenPath_AppliesParticipantAndDoesNotStartAssistant()
    {
        var speechAssistantSessionController = new Mock<ISpeechAssistantSessionController>();

        var studyTelemetryContext = RenderWithUrl(
            "https://localhost/umfrage/x9jdln",
            speechAssistantSessionController);

        speechAssistantSessionController.Verify(service => service.StopAsync(CancellationToken.None), Times.Never);
        Assert.Equal("x9jdln", studyTelemetryContext.ParticipantId);
    }

    [Theory]
    [InlineData("https://localhost/umfrage/x9jdln/variante/X")]
    [InlineData("https://localhost/umfrage/x9jdln/aufgabe/t05")]
    [InlineData("https://localhost/umfrage/x9jdln/aufgabe/T05/variante/Y")]
    public void OnInitialized_WithUmfrageSegmentPath_AppliesNoStudyContext(string url)
    {
        var studyTelemetryContext = RenderWithUrl(url);

        Assert.Null(studyTelemetryContext.ParticipantId);
    }

    [Theory]
    [InlineData("https://localhost/umfrage/x9jdln/aufgabe")]
    [InlineData("https://localhost/umfrage/x9jdln/aufgabe/toolongtaskid12345")]
    [InlineData("https://localhost/umfrage/x9jdln/aufgabe/t05/extra")]
    [InlineData("https://localhost/umfrage/x9jdln/variante/B/aufgabe/t05")]
    [InlineData("https://localhost/umfrage/x9jdln/variante/B")]
    [InlineData("https://localhost/umfrage/x9jdln/aufgabe/T01/variante/V0")]
    public void OnInitialized_WithMalformedTaskUrl_AppliesNoStudyContext(string url)
    {
        var studyTelemetryContext = RenderWithUrl(url);

        Assert.Null(studyTelemetryContext.ParticipantId);
    }

    [Theory]
    [InlineData("https://localhost/")]
    [InlineData("https://localhost/umfrage/")]
    [InlineData("https://localhost/umfrage/sh0rt")]                      // Token mit nur fünf Zeichen
    [InlineData("https://localhost/umfrage/Uppercase99")]
    [InlineData("https://localhost/umfrage/x9jdln/foo/A")]
    [InlineData("https://localhost/umfrage/x9jdln/variante/a_b")]
    [InlineData("https://localhost/umfrage/x9jdln/extra/segment/here")]
    [InlineData("https://localhost/#pid=P123&tid=T05&var=b")]            // URL-Fragmente begründen keine Studienidentität
    public void OnInitialized_WithNonStudyOrMalformedUrl_AppliesNoStudyContext(string url)
    {
        var studyTelemetryContext = RenderWithUrl(url);

        Assert.Null(studyTelemetryContext.ParticipantId);
    }
}
