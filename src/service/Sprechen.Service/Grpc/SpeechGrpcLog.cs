using Microsoft.Extensions.Logging;

namespace Sprechen.Service.Grpc;

/// <summary>Stellt den gemeinsamen Logger der gRPC-Sprachendpunkte bereit.</summary>
internal sealed class SpeechGrpcLog(ILogger logger)
{
    internal ILogger Logger { get; } = logger ?? throw new ArgumentNullException(nameof(logger));
}
