using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Sprechen.Web.HostSupport.Endpoints;

/// <summary>
/// Protokolliert Dialogentscheidungen über einen eigenen Endpunkt mit einer getrennten Liste erlaubter Felder.
/// </summary>
internal static class DialogDecisionDiagnosticsEndpoint
{
    internal static void MapDialogDecisionDiagnosticsEndpoint(this WebApplication app)
    {
        app.MapPost("/api/dialog-decision-diagnostics", (
            HttpRequest request,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken) =>
            DiagnosticsRequestHandler.HandleAsync(
                request,
                loggerFactory,
                cancellationToken,
                LoggableFields,
                "E_DIALOG_DECISION_DIAGNOSTICS_PAYLOAD_INVALID",
                "Sprechen.Voice.DialogDecisionDiagnostics",
                static (logger, report) => logger.LogInformation("dialog_decision {report}", report)))
            .AllowAnonymous().DisableAntiforgery();
    }


    private static readonly string[] LoggableFields =
    [
        "event",
        "name",
        "fields",
        "sessionId",
        "clientCorrelationId",
        "operatingMode",
    ];
}
