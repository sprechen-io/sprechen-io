using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Sprechen.Web.HostSupport.Extensions;
using Xunit;

namespace Sprechen.Web.HostSupport.Tests.Extensions;

public sealed class HtmlResponseHeadersExtensionsTests
{
    [Theory]
    [InlineData("GET", "text/html", true)]
    [InlineData("HEAD", "application/json, TEXT/HTML;q=0", true)]
    [InlineData("GET", "application/json", false)]
    [InlineData("GET", null, false)]
    [InlineData("GET", "   ", false)]
    [InlineData("POST", "text/html", false)]
    public async Task HtmlResponseHeaders_FollowRequestMethodAndAccept(
        string method,
        string? accept,
        bool expectsHeaders)
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        var app = new ApplicationBuilder(services);
        app.UseNoCacheForHtmlResponses();
        app.UseSpeechSecurityHeaders();
        app.Run(async context =>
        {
            var headers = context.Response.Headers;
            if (expectsHeaders)
            {
                Assert.Equal("no-store, no-cache, must-revalidate, max-age=0", headers.CacheControl.ToString());
                Assert.Equal("no-cache", headers.Pragma.ToString());
                Assert.Equal("0", headers.Expires.ToString());
                Assert.Equal("microphone=(self), autoplay=(self)", headers["Permissions-Policy"].ToString());
            }
            else
            {
                Assert.False(headers.ContainsKey("Cache-Control"));
                Assert.False(headers.ContainsKey("Pragma"));
                Assert.False(headers.ContainsKey("Expires"));
                Assert.False(headers.ContainsKey("Permissions-Policy"));
            }

            context.Response.StatusCode = StatusCodes.Status202Accepted;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync("{\"ok\":true}");
        });

        var pipeline = app.Build();

        using var responseBody = new MemoryStream();
        var context = new DefaultHttpContext();
        context.Response.Body = responseBody;
        context.Request.Method = method;
        context.Request.Headers.Accept = accept;

        await pipeline(context);

        Assert.Equal(StatusCodes.Status202Accepted, context.Response.StatusCode);
        Assert.Equal("application/json", context.Response.ContentType);
        responseBody.Position = 0;
        using var reader = new StreamReader(responseBody);
        Assert.Equal("{\"ok\":true}", await reader.ReadToEndAsync());
    }
}
