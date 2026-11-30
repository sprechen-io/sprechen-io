using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Sprechen.Web.HostSupport.Endpoints;

internal static class DiagnosticsRequestHandler
{
    internal static async Task<IResult> HandleAsync(
        HttpRequest request,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken,
        IReadOnlyList<string> loggableFields,
        string invalidPayloadError,
        string loggerCategory,
        Action<ILogger, string> logReport)
    {
        JsonDocument doc;
        try
        {
            doc = await JsonDocument.ParseAsync(request.Body, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
        }
        catch (JsonException)
        {
            return Results.BadRequest(new { error = invalidPayloadError });
        }

        using (doc)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return Results.BadRequest(new { error = invalidPayloadError });
            }

            var logger = loggerFactory.CreateLogger(loggerCategory);
            var report = DiagnosticsReportProjection.Project(doc.RootElement, loggableFields);
            logReport(logger, report);

            return Results.NoContent();
        }
    }
}
