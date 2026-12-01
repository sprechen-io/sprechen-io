using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sprechen.Speech.App.MicrophoneRecording.Extensions;

namespace Sprechen.Speech.App.BrowserInfrastructure.Extensions;

internal static class BrowserCaptureRegistration
{
    internal static void AddServices(IServiceCollection services)
    {
        services.TryAddScoped<IEarconPlayer, EarconPlayer>();
        services.TryAddScoped<IPcmAudioPlayer, PcmAudioPlayer>();
        services.AddMicrophoneRecording();
        services.TryAddScoped<IUserSpeechBargeInHandler, UserSpeechBargeInHandler>();
        services.TryAddScoped<IMicGatePolicyResolver, MicGatePolicyResolver>();
        services.TryAddScoped<MicGateLifecycleObserver>();
        services.TryAddScoped<IMicGateState>(serviceProvider => serviceProvider.GetRequiredService<MicGateLifecycleObserver>());
    }
}
