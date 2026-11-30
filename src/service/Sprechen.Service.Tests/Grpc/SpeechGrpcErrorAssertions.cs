using Grpc.Core;
using Sprechen.Proto.Transport;
using Xunit;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc;

internal static class SpeechGrpcErrorAssertions
{
    internal static void AssertErrorCode(RpcException exception, SprechenProto.SprechenErrorCode expected)
    {
        Assert.True(SprechenGrpcErrorMetadata.TryGetErrorCode(exception, out var actual));
        Assert.Equal(expected, actual);
    }
}
