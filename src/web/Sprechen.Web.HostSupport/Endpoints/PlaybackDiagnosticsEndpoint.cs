using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Sprechen.Web.HostSupport.Endpoints;

// Clientberichte ergänzen die Dienstprotokolle um Wiedergabezähler, AudioContext-Zustand und Sichtbarkeitswechsel.
// Der Endpunkt protokolliert die ausgewählten Felder. Die Aktivierung des Sendens entscheidet der Client.
/// <summary>
/// Nimmt Diagnoseberichte des Players entgegen, um Wiedergabeprobleme serverseitig untersuchen zu können.
/// </summary>
internal static class PlaybackDiagnosticsEndpoint
{
    internal static void MapPlaybackDiagnosticsEndpoint(this WebApplication app)
    {
        app.MapPost("/api/playback-diagnostics", (
            HttpRequest request,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken) =>
            DiagnosticsRequestHandler.HandleAsync(
                request,
                loggerFactory,
                cancellationToken,
                LoggableFields,
                "E_PLAYBACK_DIAGNOSTICS_PAYLOAD_INVALID",
                "Sprechen.Voice.PlaybackDiagnostics",
                static (logger, report) => logger.LogInformation("playback_diagnostic {report}", report)))
            .AllowAnonymous().DisableAntiforgery();
    }


    private static readonly string[] LoggableFields =
    [
        "event",
        "utteranceSeq",
        "ts",
        "writtenSeconds",
        "playedOutSeconds",
        "underruns",
        "underrunOutputFrames",
        "silentOutputWindows",
        "maxContiguousSilentMs",
        "outputSampleRate",
        "keepAlive",
        "playbackPath",
        "streamingSinkStatus",
        "firstContentLeadMs",
        "firstContentCtxState",
        "droppedFrames",
        "starvedQuanta",
        "onsetPeakDbfs",
        "onsetFrames",
        "drainOutcome",
        "drainMs",
        "ctxState",
        "ctxStateEvents",
        "visibilityEvents",
        "sessionId",
        "clientCorrelationId",
        "operatingMode",
    ];
}
