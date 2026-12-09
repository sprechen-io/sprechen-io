using System.Net.Http.Json;
using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.Speech.App.BrowserInfrastructure.Services;

/// <summary>
/// Sendet Berichte über ausgebliebene Aktivierungen ohne Gerätefreigabe,
/// damit Aktivierungsfehler auch ohne zuvor eingeschaltete Browserdiagnose untersuchbar sind.
/// </summary>
/// <remarks>
/// Die Nutzlast enthält Längen, Tokenanzahl, Konfidenz, Auswertungsstatus und erwartete
/// Aktivierungsformen, aber kein erkanntes Transkript. Damit lassen sich Erkennungs- und
/// Zuordnungsprobleme untersuchen, ohne die erkannte Äußerung zu übertragen.
/// Ein Versandfehler darf die Hörschleife nicht unterbrechen.
/// </remarks>
internal sealed class HttpWakeMissDiagnosticsReporter : IWakeMissDiagnosticsReporter, IDisposable
{
    private const string Endpoint = "/api/wake-diagnostics";
    private const int Idle = 0;
    private const int Sending = 1;
    private const int Closed = 2;

    private readonly HttpClient _httpClient;
    private readonly IDiagnosticOperatingMode _operatingMode;
    private int _state;

    public HttpWakeMissDiagnosticsReporter(HttpClient httpClient, IDiagnosticOperatingMode operatingMode)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _operatingMode = operatingMode ?? throw new ArgumentNullException(nameof(operatingMode));
    }

    public ValueTask ReportAsync(WakeMissDiagnosticsReport report, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(report);

        if (cancellationToken.IsCancellationRequested
            || Interlocked.CompareExchange(ref _state, Sending, Idle) != Idle)
        {
            return ValueTask.CompletedTask;
        }

        // Der optionale Versand bleibt auf einen laufenden Bericht pro Browsersitzung begrenzt.
        _ = SendAsync(report, cancellationToken);
        return ValueTask.CompletedTask;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _state, Closed) != Closed)
        {
            _httpClient.Dispose();
        }
    }

    private async Task SendAsync(WakeMissDiagnosticsReport report, CancellationToken cancellationToken)
    {
        try
        {
            var payload = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["event"] = "wake_miss_report",
                ["ts"] = DateTimeOffset.UtcNow.ToString("O"),
                ["transcriptLength"] = report.TranscriptLength,
                ["normalizedTranscriptLength"] = report.NormalizedTranscriptLength,
                ["tokenCount"] = report.TokenCount,
                ["evaluationStatus"] = report.EvaluationStatus,
                ["confidencePercent"] = report.ConfidencePercent,
                ["activationForms"] = report.ActivationForms,
                ["recognitionOnlyActivationForms"] = report.RecognitionOnlyActivationForms
            };
            if (_operatingMode.IsDiagnostic)
            {
                payload["sessionId"] = _operatingMode.SessionId;
                payload["clientCorrelationId"] = _operatingMode.ClientCorrelationId;
                payload["operatingMode"] = _operatingMode.OperatingModeMarker;
            }

            using var response = await _httpClient
                .PostAsJsonAsync(Endpoint, payload, cancellationToken)
                .ConfigureAwait(false);
        }
        catch
        {
            // Ein Fehler der optionalen Diagnose darf die Hörschleife nicht unterbrechen.
        }
        finally
        {
            Interlocked.CompareExchange(ref _state, Idle, Sending);
        }
    }
}
