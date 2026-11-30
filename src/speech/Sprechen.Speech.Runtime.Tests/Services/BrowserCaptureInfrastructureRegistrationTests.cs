using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Sprechen.Speech.App.BrowserInfrastructure.Extensions;

namespace Sprechen.Speech.Runtime.Tests.Services;

[Collection(nameof(MicrophoneRecorderTestCollection))]
public sealed class BrowserCaptureInfrastructureRegistrationTests : TestContext
{
    [Fact]
    public void CaptureInfrastructure_UsesOneScopedRecorderForAllBrowserLifecyclePorts()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IJSRuntime>(JSInterop.JSRuntime);
        services.AddSpeechBrowserCaptureInfrastructure();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var recorder = scope.ServiceProvider.GetRequiredService<IMicrophoneRecorder>();
        var processing = scope.ServiceProvider.GetRequiredService<ICaptureTrackProcessingReader>();
        var micGate = scope.ServiceProvider.GetRequiredService<IMicGateBrowserBridge>();

        Assert.Same(recorder, processing);
        Assert.Same(recorder, micGate);
    }

    [Fact]
    public void CaptureInfrastructure_SecondCallRegistersASecondRecorder()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IJSRuntime>(JSInterop.JSRuntime);
        services.AddSpeechBrowserCaptureInfrastructure();
        services.AddSpeechBrowserCaptureInfrastructure();

        Assert.Equal(2, services.Count(descriptor => descriptor.ServiceType == typeof(MicrophoneRecorder)));
    }
}
