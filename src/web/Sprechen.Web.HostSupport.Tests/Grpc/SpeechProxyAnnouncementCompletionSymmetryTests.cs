using Microsoft.Extensions.Logging;
using Sprechen.Proto.Transport;
using Sprechen.Web.HostSupport.Grpc.Adapter;
using Sprechen.Web.HostSupport.Tests.TestDoubles;
using Xunit;
using static Sprechen.Web.HostSupport.Tests.Grpc.SpeechProxyTestCall;

namespace Sprechen.Web.HostSupport.Tests.Grpc;

/// <summary>
/// Prüft übereinstimmende Logstufen für Beginn und Abschluss einer Sprachausgabe.
/// Hinweise auf fehlende Eingabe und behebbare Fehler verwenden Information, gewöhnliche Prompts Debug.
/// Abbrüche behalten die jeweilige Stufe und die bis dahin erfassten Chunk- und Bytezahlen.
/// </summary>
public sealed class SpeechProxyAnnouncementCompletionSymmetryTests
{
    [Theory]
    [InlineData(SprechenGrpcAnnouncementMetadata.NoInputKind)]
    [InlineData(SprechenGrpcAnnouncementMetadata.RecoverableFailureKind)]
    public async Task AnAnnouncementReadableWithoutDebug_HasACompletionReadableThere_Too(string announcementKind)
    {
        var logger = await ForwardAnnouncementAsync(announcementKind);

        Assert.Equal(LogLevel.Information, LevelOf(logger, "started"));
        Assert.Equal(LogLevel.Information, LevelOf(logger, "completed"));
    }

    [Theory]
    [InlineData(SprechenGrpcAnnouncementMetadata.PromptKind)]
    [InlineData(null)]
    public async Task AnOrdinaryPrompt_StaysAtDebugOnBothHalves(string? announcementKind)
    {
        // Gewöhnliche Prompts sollen auf beiden Seiten bei Debug bleiben.
        var logger = await ForwardAnnouncementAsync(announcementKind);

        Assert.Equal(LogLevel.Debug, LevelOf(logger, "started"));
        Assert.Equal(LogLevel.Debug, LevelOf(logger, "completed"));
    }

    [Theory]
    [InlineData(SprechenGrpcAnnouncementMetadata.NoInputKind, LogLevel.Information)]
    [InlineData(SprechenGrpcAnnouncementMetadata.PromptKind, LogLevel.Debug)]
    public async Task AnAbandonedAnnouncement_EndsOnTheRecordAtItsOwnLevel(
        string announcementKind,
        LogLevel expected)
    {

        var logger = await ForwardAnnouncementAsync(announcementKind, abortAfterFirstChunk: true);

        var aborted = Single(logger, "aborted");
        Assert.Equal(expected, aborted.Level);
        Assert.DoesNotContain(
            logger.Entries,
            e => e.Message.Contains("Proxy TextToSpeechToStream completed", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AnAbandonedAnnouncement_SaysHowMuchTheParticipantGot()
    {
        // Die Abbruchmeldung soll die bis dahin erfassten Chunks und Bytes enthalten.
        var logger = await ForwardAnnouncementAsync(
            SprechenGrpcAnnouncementMetadata.NoInputKind, abortAfterFirstChunk: true);

        var aborted = Single(logger, "aborted");
        Assert.Contains("chunkCount=1", aborted.Message, StringComparison.Ordinal);
        Assert.Contains("byteCount=2", aborted.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheCompletionCarriesTheCountersThatSayAudioWasProduced()
    {

        var logger = await ForwardAnnouncementAsync(SprechenGrpcAnnouncementMetadata.NoInputKind);

        var completed = Single(logger, "completed");
        Assert.Contains("chunkCount=1", completed.Message, StringComparison.Ordinal);
        Assert.Contains("byteCount=2", completed.Message, StringComparison.Ordinal);
    }

    private static LogLevel LevelOf(RecordingLogger<SpeechProxyService> logger, string half)
        => Single(logger, half).Level;

    private static (LogLevel Level, EventId EventId, string Message, Exception? Exception) Single(
        RecordingLogger<SpeechProxyService> logger,
        string half)
        => Assert.Single(
            logger.Entries,
            e => e.Message.Contains($"Proxy TextToSpeechToStream {half}", StringComparison.Ordinal));
}
