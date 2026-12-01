using Google.Protobuf;
using Grpc.Core;
using Sprechen.Service.Abstractions;
using Sprechen.Service.Grpc;
using Sprechen.Tests.TestDoubles;
using Xunit;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc;

public sealed class GrpcAudioChunkStreamReaderKeytermTests
{
    [Fact]
    public async Task ReadStartAsync_AdmitsTheLargestRequestTheClientsProjectionWillEmit()
    {
        // Die Zusammensetzung muss das zulässige Begriffsbudget auch beim Einlesen bestimmen.
        var chunk = CreateStartChunk();
        chunk.KeytermComposition = SprechenProto.KeytermComposition.WithoutServerBase;
        chunk.Keyterms.AddRange(Enumerable.Range(0, SpeechKeytermPolicy.MaximumCountWithoutServerBase)
            .Select(index => $"term{index}"));
        var start = await ReadStartAsync(chunk);

        Assert.NotNull(start.Keyterms);
        Assert.Equal(KeytermComposition.WithoutServerBase, start.Keyterms!.Composition);
        Assert.True(
            start.Keyterms.Terms.Count > SpeechKeytermPolicy.MaximumCount,
            $"A without-server-base turn may carry up to {SpeechKeytermPolicy.MaximumCountWithoutServerBase} "
            + $"terms; the reader admitted only {start.Keyterms.Terms.Count}, which is the with-server-base "
            + "budget applied to a turn that asked for its terms alone.");
    }

    [Fact]
    public async Task ReadStartAsync_WithServerBase_StillHoldsTheReservedBudget()
    {
        // Mit Servervokabular bleibt das kleinere Budget für Clientbegriffe bestehen.
        var chunk = CreateStartChunk();
        chunk.Keyterms.AddRange(Enumerable.Range(0, SpeechKeytermPolicy.MaximumCount + 5)
            .Select(index => $"term{index}"));
        await Assert.ThrowsAsync<RpcException>(() => ReadStartAsync(chunk));
    }

    [Fact]
    public async Task ReadStartAsync_WithoutServerBaseAndNoTerms_IsNotTheSameAsSayingNothing()
    {
        var chunk = CreateStartChunk();
        chunk.KeytermComposition = SprechenProto.KeytermComposition.WithoutServerBase;
        var start = await ReadStartAsync(chunk);

        // Eine leere Liste ohne Servervokabular bleibt von fehlenden Erkennungshinweisen unterscheidbar.
        Assert.NotNull(start.Keyterms);
        Assert.Empty(start.Keyterms!.Terms);
        Assert.Equal(KeytermComposition.WithoutServerBase, start.Keyterms.Composition);
    }

    [Fact]
    public async Task ReadStartAsync_NoKeytermsAndNoComposition_LeavesTheRequestUnbiased()
    {
        var start = await ReadStartAsync(CreateStartChunk());

        Assert.Null(start.Keyterms);
    }

    [Fact]
    public async Task ReadStartAsync_ValidKeyterms_ReturnsTrimmedBoundedSnapshot()
    {
        var chunk = CreateStartChunk();
        chunk.Keyterms.Add("  Einfaches Beispiel  ");
        chunk.Keyterms.Add("Komplexes Beispiel");
        var start = await ReadStartAsync(chunk);

        Assert.NotNull(start.Keyterms);
        Assert.Equal(["Einfaches Beispiel", "Komplexes Beispiel"], start.Keyterms!.Terms);
        // Ohne explizite Zusammensetzung gilt WithServerBase.
        Assert.Equal(KeytermComposition.WithServerBase, start.Keyterms.Composition);
    }

    [Fact]
    public async Task ReadStartAsync_TooManyKeyterms_ReturnsCodedInvalidArgument()
    {
        var chunk = CreateStartChunk();
        chunk.Keyterms.Add(Enumerable.Range(0, SpeechKeytermPolicy.MaximumCount + 1)
            .Select(index => $"term-{index}"));

        await AssertInvalidKeytermsAsync(chunk);
    }

    [Theory]
    [InlineData("   ")]
    [InlineData("line\nbreak")]
    public async Task ReadStartAsync_InvalidKeytermContent_ReturnsCodedInvalidArgument(string keyterm)
    {
        var chunk = CreateStartChunk();
        chunk.Keyterms.Add(keyterm);

        await AssertInvalidKeytermsAsync(chunk);
    }

    [Fact]
    public async Task ReadStartAsync_OversizedKeyterm_ReturnsCodedInvalidArgument()
    {
        var chunk = CreateStartChunk();
        chunk.Keyterms.Add(new string('x', SpeechKeytermPolicy.MaximumTermLength + 1));

        await AssertInvalidKeytermsAsync(chunk);
    }

    [Fact]
    public async Task ReadStartAsync_ExcessiveAggregateKeytermBytes_ReturnsCodedInvalidArgument()
    {
        var chunk = CreateStartChunk();
        chunk.Keyterms.Add(Enumerable.Range(0, 5).Select(index => $"{index}-{new string('x', 118)}"));

        await AssertInvalidKeytermsAsync(chunk);
    }

    private static SprechenProto.AudioChunk CreateStartChunk()
        => new()
        {
            Data = ByteString.CopyFrom([0x1]),
            MimeType = SprechenProto.AudioMimeType.AudioPcm,
            LanguageCode = "de"
        };

    private static Task<GrpcAudioChunkStreamStart> ReadStartAsync(SprechenProto.AudioChunk chunk)
    {
        var stream = SequenceAsyncStreamReader<SprechenProto.AudioChunk>.IgnoringCancellation([chunk]);
        return new GrpcAudioChunkStreamReader().ReadStartAsync(stream, CancellationToken.None);
    }

    private static async Task AssertInvalidKeytermsAsync(SprechenProto.AudioChunk chunk)
    {
        var exception = await Assert.ThrowsAsync<RpcException>(() => ReadStartAsync(chunk));

        Assert.Equal(StatusCode.InvalidArgument, exception.StatusCode);
        SpeechGrpcErrorAssertions.AssertErrorCode(exception, SprechenProto.SprechenErrorCode.SpeechKeytermsInvalid);
    }
}
