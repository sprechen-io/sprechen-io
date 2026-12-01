using Google.Protobuf;
using Grpc.Core;
using Microsoft.Extensions.Logging;
using Sprechen.Tests.TestDoubles;
using Sprechen.Web.HostSupport.Grpc.Adapter;
using Sprechen.Web.HostSupport.Tests.TestDoubles;
using Xunit;
using static Sprechen.Web.HostSupport.Tests.Grpc.SpeechProxyTestCall;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Web.HostSupport.Tests.Grpc;

/// <summary>
/// Prüft die Unterscheidung zwischen fehlgeschlagenem Aufruf, angefordertem Abbruch und erfolgreich empfangenem leerem Transkript.
/// Die Abschlussmeldung enthält den Ergebnisstatus sowie Chunk- und Bytezahlen.
/// </summary>
public sealed class SpeechProxyRecognitionTerminalTests
{
    private readonly RecordingLogger<SpeechProxyService> _logger = new();

    [Fact]
    public async Task BackendCancellation_WithTheCallerStillConnected_IsNotAnsweredWithAnEmptyTranscript()
    {
        var proxy = CreateRecognitionProxy(Task.FromException<SprechenProto.SpeechTranscript>(
            new RpcException(new Status(StatusCode.Cancelled, "backend cancelled"))));

        var thrown = await Record.ExceptionAsync(() =>
            proxy.SpeechToText(CreateAudioRequestStream(), CreateContext("SpeechToText")));

        // Ein Backendabbruch bei weiterhin verbundenem Aufrufer muss als Fehler weitergegeben werden, statt wie ein erfolgreiches leeres Transkript zu erscheinen.
        Assert.NotNull(thrown);
        Assert.IsType<RpcException>(thrown);

        var terminal = Assert.Single(TerminalEntries());
        Assert.Equal(LogLevel.Warning, terminal.Level);
        Assert.Contains("terminal=Failed", terminal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CallerThatWentAway_IsStillAnsweredWithAnEmptyTranscript()
    {
        using var callerGone = new CancellationTokenSource();
        await callerGone.CancelAsync();

        var proxy = CreateRecognitionProxy(Task.FromException<SprechenProto.SpeechTranscript>(
            new RpcException(new Status(StatusCode.Cancelled, "caller went away"))));

        var response = await proxy.SpeechToText(CreateAudioRequestStream(), CreateContext("SpeechToText", callerGone.Token));


        Assert.Equal(string.Empty, response.Text);

        var terminal = Assert.Single(TerminalEntries());
        Assert.Contains("terminal=CallerGone", terminal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EmptyTranscriptFromACompletedCall_StaysADomainResult()
    {
        var proxy = CreateRecognitionProxy(Task.FromResult(new SprechenProto.SpeechTranscript()));

        var response = await proxy.SpeechToText(CreateAudioRequestStream(), CreateContext("SpeechToText"));

        // Ein erfolgreich abgeschlossener Aufruf ohne erkannten Text bleibt ein leeres Ergebnis und wird nicht als Transportfehler behandelt.
        Assert.Equal(string.Empty, response.Text);

        var terminal = Assert.Single(TerminalEntries());
        Assert.Contains("terminal=Empty", terminal.Message, StringComparison.Ordinal);

        // Leere Ergebnisse sollen auch bei deaktivierten Debug-Meldungen erkennbar bleiben.
        Assert.Equal(LogLevel.Information, terminal.Level);
    }

    [Fact]
    public async Task EveryRecognition_LeavesExactlyOneTerminalLine()
    {
        var proxy = CreateRecognitionProxy(Task.FromResult(new SprechenProto.SpeechTranscript { Text = "einfaches Beispiel" }));

        await proxy.SpeechToText(CreateAudioRequestStream(), CreateContext("SpeechToText"));


        Assert.Single(_logger.Entries, entry => entry.Message.Contains("Proxy SpeechToText started", StringComparison.Ordinal));

        var terminal = Assert.Single(TerminalEntries());
        Assert.Contains("terminal=Transcript", terminal.Message, StringComparison.Ordinal);
        Assert.Contains("transcriptLength=18", terminal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheTerminalLine_SaysHowMuchAudioTheRecognitionCarried()
    {
        var proxy = CreateRecognitionProxy(Task.FromResult(new SprechenProto.SpeechTranscript { Text = "Beta" }));

        await proxy.SpeechToText(Chunks(3, bytesEach: 4), CreateContext("SpeechToText"));

        // Chunk- und Bytezahlen ergänzen die Startmeldung.
        var terminal = Assert.Single(TerminalEntries());
        Assert.Contains("chunks=3", terminal.Message, StringComparison.Ordinal);
        Assert.Contains("bytes=12", terminal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AStreamThatCarriedNothing_IsDistinguishableFromOneThatDid()
    {
        var proxy = CreateRecognitionProxy(Task.FromException<SprechenProto.SpeechTranscript>(
            new RpcException(new Status(StatusCode.Cancelled, "cancelled before any audio"))));

        await Record.ExceptionAsync(() =>
            proxy.SpeechToText(Chunks(0, bytesEach: 0), CreateContext("SpeechToText")));

        // Auch im Fehlerfall müssen die bis dahin erfassten Zähler im Abschluss stehen.
        var terminal = Assert.Single(TerminalEntries());
        Assert.Contains("terminal=Failed", terminal.Message, StringComparison.Ordinal);
        Assert.Contains("chunks=0", terminal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ACancelledLanguageLookup_IsNotAnsweredWithAnEmptyLanguageList()
    {
        var backend = new FakeSupportedLanguagesClient((_, _) =>
            throw new RpcException(new Status(StatusCode.Cancelled, "backend cancelled")));
        var proxy = new SpeechProxyService(backend, _logger);

        var thrown = await Record.ExceptionAsync(() =>
            proxy.GetSupportedLanguages(new Google.Protobuf.WellKnownTypes.Empty(), CreateContext("SpeechToText")));

        // Eine fehlgeschlagene Sprachabfrage darf nicht als erfolgreich gelieferte leere Liste erscheinen; Verbraucher müssen den Fehler erkennen können.
        Assert.NotNull(thrown);
        Assert.IsType<RpcException>(thrown);
    }

    private IEnumerable<(LogLevel Level, EventId EventId, string Message, Exception? Exception)> TerminalEntries()
        => _logger.Entries.Where(entry =>
            entry.Message.Contains("Proxy SpeechToText terminal", StringComparison.Ordinal));

    private SpeechProxyService CreateRecognitionProxy(Task<SprechenProto.SpeechTranscript> response)
        => new(CreateRecognitionBackend(response), _logger);

    private static SequenceAsyncStreamReader<SprechenProto.AudioChunk> Chunks(int count, int bytesEach)
        => SequenceAsyncStreamReader<SprechenProto.AudioChunk>.IgnoringCancellation([.. Enumerable.Range(0, count).Select(_ => new SprechenProto.AudioChunk
        {
            Data = ByteString.CopyFrom(new byte[bytesEach]),
            MimeType = SprechenProto.AudioMimeType.AudioPcm,
            LanguageCode = "de"
        })]);
}
