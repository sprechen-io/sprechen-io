using Grpc.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using Sprechen.Proto.Transport;
using Sprechen.Service.Extensions;
using Sprechen.Service.Grpc;
using Sprechen.Service.Tests.TestDoubles;
using Xunit;
using SprechenProto = Sprechen.Proto;

namespace Sprechen.Service.Tests.Grpc.Cross;

public sealed class ProviderExceptionToRpcMapperTests
{
    [Fact]
    public void MapRateLimited_ReturnsCodedResourceExhausted_AndLogsUnderTheServiceCategory()
    {
        const string serviceCategory = "Sprechen.Service.Grpc.SpeechGrpcService";
        var logger = new RecordingLogger<SpeechGrpcService>();
        var logProvider = new Mock<ILoggerProvider>();
        logProvider.Setup(provider => provider.CreateLogger(It.IsAny<string>())).Returns(logger);
        var builder = WebApplication.CreateBuilder();
        builder.AddSprechenService();
        builder.Logging.ClearProviders();
        builder.Logging.AddProvider(logProvider.Object);
        builder.Logging.AddFilter(static (category, level) => category == serviceCategory && level == LogLevel.Warning);
        using var services = builder.Services.BuildServiceProvider();
        var mapper = services.GetRequiredService<ProviderExceptionToRpcMapper>();
        var providerException = new SpeechProviderRateLimitedException("Deepgram", "listen");

        var rpcException = mapper.MapRateLimited(providerException, "SpeechToText", "Speech-to-text", "corr-1");

        Assert.Equal(StatusCode.ResourceExhausted, rpcException.StatusCode);
        Assert.True(SprechenGrpcErrorMetadata.TryGetErrorCode(rpcException, out var errorCode));
        Assert.Equal(SprechenProto.SprechenErrorCode.ProviderRateLimited, errorCode);
        logProvider.Verify(provider => provider.CreateLogger(serviceCategory), Times.Once);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains("corr-1", entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MapProviderFailure_ReturnsCodedInternalFailure()
    {
        var mapper = new ProviderExceptionToRpcMapper(new SpeechGrpcLog(new RecordingLogger<SpeechGrpcService>()));

        var rpcException = mapper.MapProviderFailure(
            new InvalidOperationException("provider failed"),
            "TextToSpeechToStream",
            "Text-to-speech",
            clientCorrelationId: null);

        Assert.Equal(StatusCode.Internal, rpcException.StatusCode);
        Assert.True(SprechenGrpcErrorMetadata.TryGetErrorCode(rpcException, out var errorCode));
        Assert.Equal(SprechenProto.SprechenErrorCode.ProviderFailure, errorCode);
    }
}
