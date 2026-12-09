using System.Net;
using System.Text.Json;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

public sealed class WakeDiagnosticsAdmissionTests
{
    private static readonly WakeMissDiagnosticsReport Report =
        new(12, 12, 2, "MissingLeadingWakeWord", null, ["Okay Alex"], ["Ok Alex"]);

    [Fact]
    public async Task PendingRequest_DropsRepeatedReportsWithoutEnqueueing()
    {
        using var request = new HeldWakeDiagnosticsRequest();
        using var diagnostics = new RegisteredWakeDiagnosticsFixture(request);

        await diagnostics.AdmitAsync(Report);
        await request.Body.WaitAsync(RegisteredWakeDiagnosticsFixture.Deadline);
        try
        {
            for (var report = 0; report < 3; report++)
            {
                await diagnostics.AdmitAsync(Report with { TranscriptLength = 99 });
            }

            Assert.Equal(1, request.Requests);
            Assert.True(request.IsPending);
        }
        finally
        {
            request.Complete();
        }

        var nextBody = await diagnostics.AdmitAfterPreviousAsync(request, Report);
        using var json = JsonDocument.Parse(nextBody);
        Assert.Equal(Report.TranscriptLength, json.RootElement.GetProperty("transcriptLength").GetInt32());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CompletedOrUnavailableTransport_AdmitsTheNextReport(bool failFirst)
    {
        using var request = new ImmediateWakeDiagnosticsRequest(failFirst);
        using var diagnostics = new RegisteredWakeDiagnosticsFixture(request);

        await diagnostics.AdmitAsync(Report);
        await diagnostics.AdmitAsync(Report);

        Assert.Equal(2, request.Requests);
        using var json = JsonDocument.Parse(Assert.IsType<string>(request.LastBody));
        Assert.False(json.RootElement.TryGetProperty("sessionId", out _));
        Assert.False(json.RootElement.TryGetProperty("clientCorrelationId", out _));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ClosingTheScopeOrCancellingTheWake_StopsAnAdmittedRequest(bool closeScope)
    {
        using var request = new HeldWakeDiagnosticsRequest();
        using var diagnostics = new RegisteredWakeDiagnosticsFixture(request);
        using var wake = new CancellationTokenSource();

        await diagnostics.AdmitAsync(Report, wake.Token);
        await request.Body.WaitAsync(RegisteredWakeDiagnosticsFixture.Deadline);

        if (closeScope)
        {
            diagnostics.Close();
        }
        else
        {
            wake.Cancel();
        }

        await request.Cancelled.WaitAsync(RegisteredWakeDiagnosticsFixture.Deadline);
        await diagnostics.AdmitAsync(Report, wake.Token);
        Assert.Equal(1, request.Requests);

        if (!closeScope)
        {
            await diagnostics.AdmitAfterPreviousAsync(request, Report);
            Assert.Equal(2, request.Requests);
        }
    }

    [Fact]
    public async Task AlreadyCancelledWake_DoesNotOccupyAnIdleSlot()
    {
        using var request = new ImmediateWakeDiagnosticsRequest(failFirst: false);
        using var diagnostics = new RegisteredWakeDiagnosticsFixture(request);

        await diagnostics.AdmitAsync(Report, new CancellationToken(canceled: true));
        Assert.Equal(0, request.Requests);

        await diagnostics.AdmitAsync(Report);
        Assert.Equal(1, request.Requests);
    }

    private sealed class ImmediateWakeDiagnosticsRequest(bool failFirst) : HttpMessageHandler
    {
        internal int Requests { get; private set; }

        internal string? LastBody { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            if (failFirst && Requests == 1)
            {
                return Task.FromException<HttpResponseMessage>(new HttpRequestException("Diagnostic transport unavailable."));
            }

            LastBody = request.Content?.ReadAsStringAsync(cancellationToken).GetAwaiter().GetResult();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        }
    }
}
