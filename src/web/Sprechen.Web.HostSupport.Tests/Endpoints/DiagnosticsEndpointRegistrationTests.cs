using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sprechen.Web.HostSupport.Endpoints;
using Sprechen.Web.HostSupport.Tests.TestDoubles;
using Xunit;

namespace Sprechen.Web.HostSupport.Tests.Endpoints;

public sealed class DiagnosticsEndpointRegistrationTests
{
    [Theory]
    [InlineData("capture", "CaptureDiagnostics", "CAPTURE_DIAGNOSTICS", "capture_diagnostic")]
    [InlineData("playback", "PlaybackDiagnostics", "PLAYBACK_DIAGNOSTICS", "playback_diagnostic")]
    [InlineData("wake", "WakeDiagnostics", "WAKE_DIAGNOSTICS", "wake_miss_report")]
    [InlineData("dialog-decision", "DialogDecisionDiagnostics", "DIALOG_DECISION_DIAGNOSTICS", "dialog_decision")]
    public async Task MapsAnonymousPostWithEndpointSpecificValidationAndLogging(
        string name, string category, string errorCode, string logEvent)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthorization();
        builder.Services.AddAntiforgery();
        var logs = new DiagnosticLogProvider($"Sprechen.Voice.{category}");
        builder.Logging.ClearProviders();
        builder.Logging.AddProvider(logs);

        await using var app = builder.Build();
        app.UseAuthorization();
        app.UseAntiforgery();
        app.MapCaptureDiagnosticsEndpoint();
        app.MapPlaybackDiagnosticsEndpoint();
        app.MapWakeDiagnosticsEndpoint();
        app.MapDialogDecisionDiagnosticsEndpoint();
        await app.StartAsync();

        var path = $"/api/{name}-diagnostics";
        var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints);
        var endpoint = Assert.Single(endpoints.OfType<RouteEndpoint>(), route => route.RoutePattern.RawText == path);
        Assert.NotNull(endpoint.Metadata.GetMetadata<IAllowAnonymous>());
        var antiforgery = Assert.IsAssignableFrom<IAntiforgeryMetadata>(endpoint.Metadata.GetMetadata<IAntiforgeryMetadata>());
        Assert.False(antiforgery.RequiresValidation);

        using var client = app.GetTestClient();
        using var get = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, get.StatusCode);

        using var invalidBody = new StringContent("[]", Encoding.UTF8, "application/json");
        using var invalid = await client.PostAsync(path, invalidBody);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var problem = JsonDocument.Parse(await invalid.Content.ReadAsStringAsync());
        Assert.Equal($"E_{errorCode}_PAYLOAD_INVALID", problem.RootElement.GetProperty("error").GetString());
        Assert.Empty(logs.Logger.Entries);

        using var validBody = new StringContent("""{"event":"sample","private":"exclude"}""", Encoding.UTF8, "application/json");
        using var accepted = await client.PostAsync(path, validBody);
        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
        var entry = Assert.Single(logs.Logger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Equal($"{logEvent} {{\"event\":\"sample\"}}", entry.Message);
    }

    private sealed class DiagnosticLogProvider(string category) : ILoggerProvider
    {
        public RecordingLogger<DiagnosticsEndpointRegistrationTests> Logger { get; } = new();

        public ILogger CreateLogger(string categoryName) => categoryName == category ? Logger : NullLogger.Instance;

        public void Dispose() { }
    }
}
