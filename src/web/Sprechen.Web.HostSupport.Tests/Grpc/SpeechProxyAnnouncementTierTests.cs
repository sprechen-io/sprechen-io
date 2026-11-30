using Microsoft.Extensions.Logging;
using Sprechen.Proto.Transport;
using Xunit;
using static Sprechen.Web.HostSupport.Tests.Grpc.SpeechProxyTestCall;

namespace Sprechen.Web.HostSupport.Tests.Grpc;

/// <summary>
/// Prüft die Logstufe beim Beginn unterschiedlicher Sprachausgaben.
/// Hinweise auf fehlende Eingabe und behebbare Fehler bleiben ohne Debug sichtbar; gewöhnliche Prompts bleiben bei Debug.
/// Die Sitzungskennung ermöglicht den Abgleich mit anderen Meldungen derselben Sitzung.
/// </summary>
public sealed class SpeechProxyAnnouncementTierTests
{
    [Theory]
    [InlineData(SprechenGrpcAnnouncementMetadata.NoInputKind)]
    [InlineData(SprechenGrpcAnnouncementMetadata.RecoverableFailureKind)]
    public async Task AnAnnouncementThatCanBeFalseAboutTheParticipant_StaysReadableWithoutDebug(string announcementKind)
    {
        var logger = await ForwardAnnouncementAsync(announcementKind);

        var entry = Assert.Single(
            logger.Entries,
            e => e.Message.Contains("Proxy TextToSpeechToStream started", StringComparison.Ordinal));
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Contains(announcementKind, entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnOrdinaryPrompt_StaysAtDebug()
    {
        var logger = await ForwardAnnouncementAsync(SprechenGrpcAnnouncementMetadata.PromptKind);

        var entry = Assert.Single(
            logger.Entries,
            e => e.Message.Contains("Proxy TextToSpeechToStream started", StringComparison.Ordinal));
        Assert.Equal(LogLevel.Debug, entry.Level);
    }

    [Fact]
    public async Task AnAnnouncementThatDeclaresNothing_StaysAtDebug()
    {

        var logger = await ForwardAnnouncementAsync(announcementKind: null);

        var entry = Assert.Single(
            logger.Entries,
            e => e.Message.Contains("Proxy TextToSpeechToStream started", StringComparison.Ordinal));
        Assert.Equal(LogLevel.Debug, entry.Level);
        Assert.Contains(SprechenGrpcAnnouncementMetadata.PromptKind, entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheAnnouncementLineCarriesTheSessionId_SoItCanBeJoinedToTheRecognitionsAroundIt()
    {
        // Die Sitzungskennung ermöglicht die Zuordnung zu derselben Sitzung, ohne allein Zeitstempel vergleichen zu müssen.
        var logger = await ForwardAnnouncementAsync(SprechenGrpcAnnouncementMetadata.NoInputKind, sessionId: "sess-abc");

        var entry = Assert.Single(
            logger.Entries,
            e => e.Message.Contains("Proxy TextToSpeechToStream started", StringComparison.Ordinal));
        Assert.Contains("sess-abc", entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WithoutASessionId_TheLineSaysSoRatherThanInventingOne()
    {
        var logger = await ForwardAnnouncementAsync(SprechenGrpcAnnouncementMetadata.NoInputKind, sessionId: null);

        var entry = Assert.Single(
            logger.Entries,
            e => e.Message.Contains("Proxy TextToSpeechToStream started", StringComparison.Ordinal));
        Assert.Contains("sessionId=,", entry.Message, StringComparison.Ordinal);
    }
}
