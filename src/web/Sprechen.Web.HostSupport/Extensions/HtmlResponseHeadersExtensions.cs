using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Sprechen.Web.HostSupport.Extensions;

/// <summary>
/// Setzt Antwortheader für GET- und HEAD-Anfragen mit HTML im Accept-Header.
/// </summary>
internal static class HtmlResponseHeadersExtensions
{
    private const string CacheControlHeaderName = "Cache-Control";
    private const string CacheControlHeaderValue = "no-store, no-cache, must-revalidate, max-age=0";
    private const string ExpiresHeaderName = "Expires";
    private const string ExpiresHeaderValue = "0";
    private const string PragmaHeaderName = "Pragma";
    private const string PragmaHeaderValue = "no-cache";
    private const string PermissionsPolicyHeaderName = "Permissions-Policy";

    // Mikrofon und automatische Wiedergabe auf den eigenen Ursprung begrenzen.
    // Browserfreigaben und Geräteverwaltung können die Nutzung weiterhin einschränken.
    private const string PermissionsPolicyHeaderValue = "microphone=(self), autoplay=(self)";

    /// <summary>
    /// Verhindert das Zwischenspeichern von Antworten, um veraltete Startseiten zu vermeiden.
    /// </summary>
    public static IApplicationBuilder UseNoCacheForHtmlResponses(this IApplicationBuilder app)
        => UseForHtmlRequests(app, static headers =>
        {
            headers[CacheControlHeaderName] = CacheControlHeaderValue;
            headers[PragmaHeaderName] = PragmaHeaderValue;
            headers[ExpiresHeaderName] = ExpiresHeaderValue;
        });

    /// <summary>
    /// Setzt die Permissions-Policy für Mikrofon und automatische Wiedergabe.
    /// </summary>
    public static IApplicationBuilder UseSpeechSecurityHeaders(this IApplicationBuilder app)
        => UseForHtmlRequests(app, static headers =>
            headers[PermissionsPolicyHeaderName] = PermissionsPolicyHeaderValue);

    private static IApplicationBuilder UseForHtmlRequests(
        IApplicationBuilder app,
        Action<IHeaderDictionary> applyHeaders)
    {
        ArgumentNullException.ThrowIfNull(app);

        return app.Use(async (context, next) =>
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(next);

            if (WantsHtmlResponse(context.Request))
            {
                applyHeaders(context.Response.Headers);
            }

            await next(context).ConfigureAwait(false);
        });
    }

    private static bool WantsHtmlResponse(HttpRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method))
        {
            return false;
        }

        var accept = request.Headers.Accept.ToString();
        return !string.IsNullOrWhiteSpace(accept)
            && accept.Contains("text/html", StringComparison.OrdinalIgnoreCase);
    }
}
