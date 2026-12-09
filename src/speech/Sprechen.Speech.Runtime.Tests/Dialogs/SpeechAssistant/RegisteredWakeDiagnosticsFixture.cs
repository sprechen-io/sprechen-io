using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Sprechen.Speech.App.BrowserInfrastructure.Extensions;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal sealed class RegisteredWakeDiagnosticsFixture : IDisposable
{
    internal static readonly TimeSpan Deadline = TimeSpan.FromSeconds(5);

    private readonly ServiceProvider _services;
    private readonly IServiceScope _scope;

    internal RegisteredWakeDiagnosticsFixture(HttpMessageHandler handler)
    {
        var services = new ServiceCollection();
        BrowserDiagnosticsRegistration.AddServices(services);
        services.AddSingleton<ISpeechSessionIdentity>(new FixedSpeechSessionIdentity("wake-test-session"));
        services.AddSingleton<IBrowserDebugConsole, InMemoryBrowserDebugConsole>();
        services.AddHttpClient("ContractsHttp", client => client.BaseAddress = new Uri("https://localhost/"))
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        _services = services.BuildServiceProvider(validateScopes: true);
        _scope = _services.CreateScope();
        Mode = _scope.ServiceProvider.GetRequiredService<IDiagnosticOperatingMode>();
        Reporter = _scope.ServiceProvider.GetRequiredService<IWakeMissDiagnosticsReporter>();
    }

    internal IDiagnosticOperatingMode Mode { get; }

    internal IWakeMissDiagnosticsReporter Reporter { get; }

    internal Task AdmitAsync(WakeMissDiagnosticsReport report, CancellationToken cancellationToken = default)
        => Reporter.ReportAsync(report, cancellationToken).AsTask().WaitAsync(Deadline);

    internal async Task<string> AdmitAfterPreviousAsync(HeldWakeDiagnosticsRequest request, WakeMissDiagnosticsReport report)
    {
        using var wait = new CancellationTokenSource(Deadline);
        while (!request.NextBody.IsCompleted)
        {
            wait.Token.ThrowIfCancellationRequested();
            await AdmitAsync(report, wait.Token);
            if (!request.NextBody.IsCompleted)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(10), wait.Token);
            }
        }

        return await request.NextBody;
    }

    internal void Close() => _scope.Dispose();

    public void Dispose()
    {
        Close();
        _services.Dispose();
    }
}

internal sealed class HeldWakeDiagnosticsRequest : HttpMessageHandler
{
    private readonly TaskCompletionSource<HttpResponseMessage> _response =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<string> _body = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<string> _nextBody = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _cancelled = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _requests;

    internal int Requests => Volatile.Read(ref _requests);

    internal Task<string> Body => _body.Task;

    internal Task<string> NextBody => _nextBody.Task;

    internal Task Cancelled => _cancelled.Task;

    internal bool IsPending => !_response.Task.IsCompleted && !_cancelled.Task.IsCompleted;

    internal void Complete() => _response.TrySetResult(new HttpResponseMessage(HttpStatusCode.NoContent));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var requestNumber = Interlocked.Increment(ref _requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("/api/wake-diagnostics", request.RequestUri?.AbsolutePath);
        var body = await request.Content!.ReadAsStringAsync(cancellationToken);
        if (requestNumber != 1)
        {
            _nextBody.TrySetResult(body);
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        }

        _body.TrySetResult(body);
        try
        {
            return await _response.Task.WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _cancelled.TrySetResult();
            throw;
        }
    }
}
