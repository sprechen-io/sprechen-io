using System.Text.Json;
using Sprechen.Speech.App.BrowserInfrastructure.Services;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.Runtime.Tests.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Services;

internal sealed class CaptureDiagnosticsHttpFixture : IDisposable
{
    private readonly CountingHttpMessageHandler handler = new();
    private readonly HttpClient client;
    private readonly ICaptureDiagnosticsReporter reporter;

    internal CaptureDiagnosticsHttpFixture(
        bool diagnosticsAdmitted,
        IDiagnosticOperatingMode? operatingMode = null,
        ICaptureTrackProcessingReader? trackProcessing = null)
    {
        client = new HttpClient(handler) { BaseAddress = new Uri("https://localhost/") };
        reporter = new HttpCaptureDiagnosticsReporter(
            client,
            new InMemoryBrowserDebugConsole { DiagnosticsAdmitted = diagnosticsAdmitted },
            operatingMode ?? new FixedDiagnosticOperatingMode(),
            trackProcessing);
    }

    internal int Requests => handler.Requests;

    internal ValueTask SendAsync(CaptureDiagnosticsReport report)
        => reporter.ReportAsync(report, CancellationToken.None);

    internal async Task<JsonElement> SendAndReadPayloadAsync(CaptureDiagnosticsReport report)
    {
        await SendAsync(report);
        Assert.NotNull(handler.LastBody);
        using var document = JsonDocument.Parse(handler.LastBody);
        return document.RootElement.Clone();
    }

    public void Dispose() => client.Dispose();
}
