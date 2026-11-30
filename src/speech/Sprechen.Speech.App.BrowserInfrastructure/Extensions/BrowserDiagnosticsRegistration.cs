using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Sprechen.Speech.App.BrowserInfrastructure.Extensions;

internal static class BrowserDiagnosticsRegistration
{
    internal static void AddServices(IServiceCollection services)
    {
        services.AddScoped<IBrowserDebugConsole, BrowserDebugConsole>();
        services.TryAddScoped<ISpeechSessionIdentity, BrowserSpeechSessionIdentity>();
        services.AddScoped<IDiagnosticOperatingMode, DiagnosticOperatingMode>();
        // Der Diagnosemodus gibt Aufnahmeberichte frei. Sonst gilt die Gerätefreigabe,
        // die nur bei ausdrücklicher Deaktivierung sperrt. Die Nutzlast enthält kein erkanntes
        // Transkript. Der Host protokolliert zusätzlich nur ausdrücklich zugelassene Felder.
        services.AddScoped<ICaptureDiagnosticsReporter>(serviceProvider => new HttpCaptureDiagnosticsReporter(
            serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("ContractsHttp"),
            serviceProvider.GetRequiredService<IBrowserDebugConsole>(),
            serviceProvider.GetRequiredService<IDiagnosticOperatingMode>(),
            serviceProvider.GetService<ICaptureTrackProcessingReader>()));
        // Aktivierungsfehler bleiben ohne zuvor gesetzte Gerätefreigabe diagnostizierbar.
        // Die Nutzlast enthält kein erkanntes Transkript. Der Host protokolliert
        // zusätzlich nur ausdrücklich zugelassene Felder.
        services.AddScoped<IWakeMissDiagnosticsReporter>(serviceProvider => new HttpWakeMissDiagnosticsReporter(
            serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("ContractsHttp"),
            serviceProvider.GetRequiredService<IDiagnosticOperatingMode>()));
        services.AddScoped<BrowserDebugConsoleSpeechClientTrace>();
        services.AddScoped<ISpeechClientTrace>(serviceProvider => serviceProvider.GetRequiredService<BrowserDebugConsoleSpeechClientTrace>());
        services.AddScoped<ISpeechAssistantTrace, BrowserDebugConsoleSpeechAssistantTrace>();
        services.AddScoped<IDialogDecisionSink>(serviceProvider =>
        {
            var operatingMode = serviceProvider.GetRequiredService<IDiagnosticOperatingMode>();
            var httpClient = serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient("ContractsHttp");
            return new CompositeDialogDecisionSink(
                new SpeechAssistantTraceDialogDecisionSink(
                    serviceProvider.GetRequiredService<ISpeechAssistantTrace>(),
                    operatingMode.ClientCorrelationId),
                new HttpDialogDecisionDiagnosticsReporter(httpClient, operatingMode));
        });
    }
}
