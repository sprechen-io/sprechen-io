using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Sprechen.Web.HostSupport.Extensions;
using Xunit;

namespace Sprechen.Web.HostSupport.Tests.Extensions;

public sealed class NoCacheExtensionsTests
{
    [Fact]
    public async Task UseNoCacheForHtmlResponses_WhenHtml_AddsNoStoreHeaders()
    {
        var headers = await SendGetRequestAsync(
            accept: "text/html",
            contentType: "text/html; charset=utf-8",
            body: "ok");

        Assert.Equal("no-store, no-cache, must-revalidate, max-age=0", headers["Cache-Control"].ToString());
        Assert.Equal("no-cache", headers["Pragma"].ToString());
        Assert.Equal("0", headers["Expires"].ToString());
    }

    [Fact]
    public async Task UseNoCacheForHtmlResponses_WhenNotHtml_DoesNotAddHeaders()
    {
        var headers = await SendGetRequestAsync(
            accept: "application/json",
            contentType: "application/json",
            body: "{\"ok\":true}");

        Assert.False(headers.ContainsKey("Cache-Control"));
        Assert.False(headers.ContainsKey("Pragma"));
        Assert.False(headers.ContainsKey("Expires"));
    }

    private static async Task<IHeaderDictionary> SendGetRequestAsync(string accept, string contentType, string body)
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        var app = new ApplicationBuilder(services);
        app.UseNoCacheForHtmlResponses();
        app.Run(async context =>
        {
            context.Response.ContentType = contentType;
            await context.Response.WriteAsync(body);
        });

        var pipeline = app.Build();

        using var responseBody = new MemoryStream();
        var context = new DefaultHttpContext();
        context.Response.Body = responseBody;
        context.Request.Method = HttpMethods.Get;
        context.Request.Headers.Accept = accept;

        await pipeline(context);

        return context.Response.Headers;
    }
}

