using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Logging;

namespace Sprechen.Web.HostSupport.Endpoints;

/// <summary>
/// Protokolliert Dialogentscheidungen über einen eigenen Endpunkt mit einer getrennten Liste erlaubter Felder.
/// </summary>
internal static class DialogDecisionDiagnosticsEndpoint
{
    internal static void MapDialogDecisionDiagnosticsEndpoint(this WebApplication app)
    {
        DiagnosticsRequestHandler.MapPost(app, "/api/dialog-decision-diagnostics",
            (request, loggerFactory, cancellationToken) => DiagnosticsRequestHandler.HandleAsync(
                request,
                loggerFactory,
                cancellationToken,
                LoggableFields,
                "E_DIALOG_DECISION_DIAGNOSTICS_PAYLOAD_INVALID",
                "Sprechen.Voice.DialogDecisionDiagnostics",
                static (logger, report) => logger.LogInformation("dialog_decision {report}", report)));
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
