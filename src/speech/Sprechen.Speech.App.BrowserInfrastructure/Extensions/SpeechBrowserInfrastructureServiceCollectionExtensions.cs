using Microsoft.Extensions.DependencyInjection;

namespace Sprechen.Speech.App.BrowserInfrastructure.Extensions;

/// <summary>
/// Registriert Browseradapter und ihre gemeinsamen Sitzungsinstanzen,
/// damit Mikrofonzugriff, Sperrsteuerung und Diagnose dieselben Zuständigkeiten verwenden.
/// </summary>
public static class SpeechBrowserInfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddSpeechBrowserInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        BrowserContractsRegistration.AddServices(services);
        BrowserSettingsRegistration.AddLanguageServices(services);
        BrowserDiagnosticsRegistration.AddServices(services);
        BrowserSettingsRegistration.AddPreferences(services);
        services.AddScoped<IBootStatusBrowserBridge, BootStatusBrowserBridge>();

        return services;
    }

    public static IServiceCollection AddSpeechBrowserCaptureInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        BrowserCaptureRegistration.AddServices(services);

        return services;
    }
}
