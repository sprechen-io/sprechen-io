using Grpc.Core;

namespace Sprechen.Speech.App.GrpcInfrastructure.Services;

/// <summary>
/// Hält Versuchszähler, gRPC-Status, PCM-Einreihestatus und den Stand des
/// gemeinsamen absichtlichen Abbruchsignals für die Wiederholungsentscheidung fest.
/// </summary>
internal sealed class TextToSpeechAttemptFailure(
    int physicalAttempt,
    Status transportStatus,
    TextToSpeechPcmEnqueueState enqueueState,
    bool intentionalCancellationRequested)
{
    internal int PhysicalAttempt { get; } = physicalAttempt;
    internal Status TransportStatus { get; } = transportStatus;
    internal TextToSpeechPcmEnqueueState EnqueueState { get; } = enqueueState;
    internal bool IntentionalCancellationRequested { get; } = intentionalCancellationRequested;
}
