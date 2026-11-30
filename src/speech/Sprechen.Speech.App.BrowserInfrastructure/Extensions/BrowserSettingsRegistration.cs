using Microsoft.Extensions.DependencyInjection;

namespace Sprechen.Speech.App.BrowserInfrastructure.Extensions;

internal static class BrowserSettingsRegistration
{
    internal static void AddLanguageServices(IServiceCollection services)
    {
        services.AddScoped<IUserLanguageSettingsStore, UserLanguageSettingsStore>();
        services.AddScoped<IBrowserLanguageProvider, BrowserLanguageProvider>();
    }

    internal static void AddPreferences(IServiceCollection services)
    {
        services.AddScoped<IVoiceDialogSettingsOverrideStore, VoiceDialogSettingsOverrideStore>();
        services.AddScoped<IVoiceActivationSettings, VoiceActivationSettings>();
        services.AddScoped<IAudioOutputSettings, AudioOutputSettings>();
        services.AddScoped<IThemeSettings, ThemeSettings>();
        services.AddScoped<SpeechCaptureSettings>();
        services.AddScoped<ISpeechCaptureSilenceDebounceSettings>(serviceProvider => serviceProvider.GetRequiredService<SpeechCaptureSettings>());
        services.AddScoped<ISpeechCaptureAmplitudeThresholdSettings>(serviceProvider => serviceProvider.GetRequiredService<SpeechCaptureSettings>());
    }
}
