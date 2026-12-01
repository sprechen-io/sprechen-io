using Grpc.Core;
using Sprechen.Proto.Transport;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Grpc;

internal static class SpeechRecognitionEndpointRequest
{
    internal static string GetCorrelationId(
        IAsyncStreamReader<SprechenProto.AudioChunk> requestStream,
        ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(requestStream);
        return GetCorrelationId(context);
    }

    internal static string GetCorrelationId<TResponse>(
        IAsyncStreamReader<SprechenProto.AudioChunk> requestStream,
        IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(requestStream);
        ArgumentNullException.ThrowIfNull(responseStream);
        return GetCorrelationId(context);
    }

    private static string GetCorrelationId(ServerCallContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return SprechenGrpcCorrelationMetadata.GetOrCreateCorrelationId(context.RequestHeaders);
    }

    internal static (CancellationToken CancellationToken, GrpcAudioChunkStreamReader AudioReader, Task<GrpcAudioChunkStreamStart> StartTask)
        BeginReading(IAsyncStreamReader<SprechenProto.AudioChunk> requestStream, ServerCallContext context)
    {
        var ct = context.CancellationToken;
        var audioReader = new GrpcAudioChunkStreamReader();
        return (ct, audioReader, audioReader.ReadStartAsync(requestStream, ct));
    }

    internal static bool ShouldMapProviderException(Exception exception)
        => exception is not OperationCanceledException
            && (exception is not RpcException rpcException
                || (rpcException.StatusCode != StatusCode.Cancelled
                    && !SprechenGrpcErrorMetadata.TryGetErrorCode(rpcException, out _)));

    internal static RpcException MapProviderException(
        ProviderExceptionToRpcMapper mapper,
        Exception exception,
        string operation,
        string clientCorrelationId)
        => exception is SpeechProviderRateLimitedException rateLimited
            ? mapper.MapRateLimited(rateLimited, operation, "Speech-to-text", clientCorrelationId)
            : mapper.MapProviderFailure(exception, operation, "Speech-to-text", clientCorrelationId);
}
