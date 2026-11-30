using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Sprechen.Voice.App.Tests.TestDoubles;

internal static class SpeechInteractionSignalServiceCollectionExtensions
{
    public static (ClientMessageBus Bus, ClientMessageBusSpeechInteractionSignals Feedback)
        RegisterSpeechInteractionSignals(this IServiceCollection services, ILogger<ClientMessageBus>? logger = null)
    {
        var messageBus = new ClientMessageBus(logger ?? NullLogger<ClientMessageBus>.Instance);
        return (messageBus, services.AddSpeechInteractionSignals(messageBus));
    }

    public static ClientMessageBusSpeechInteractionSignals AddSpeechInteractionSignals(
        this IServiceCollection services,
        ClientMessageBus messageBus)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(messageBus);

        var signals = new ClientMessageBusSpeechInteractionSignals(messageBus);

        services.AddSingleton<IClientMessageBus>(messageBus);
        services.AddSingleton(signals);
        services.AddSingleton<ISpeechInteractionSignals>(signals);
        services.AddSingleton<ISpeechCaptureFeedback>(signals);
        services.AddSingleton<ISpeechCaptureRecordingIndicator>(signals);
        services.AddSingleton<ISpeechBargeInSignals>(signals);
        services.AddSingleton<IEarconFamilySignals>(signals);
        services.AddSingleton<ISpeechCaptureStoppedSignals>(signals);
        services.AddSingleton<ISpeechWakeListeningFallbackSignals>(signals);
        services.AddSingleton<SpeechCaptureSurfaceStateStore>();
        services.AddSingleton<ISpeechCaptureSurfaceState>(sp => sp.GetRequiredService<SpeechCaptureSurfaceStateStore>());

        return signals;
    }
}
