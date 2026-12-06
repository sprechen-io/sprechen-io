using Grpc.AspNetCore.Server;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Sprechen.Service.Extensions;
using Sprechen.Service.Grpc;
using Xunit;

namespace Sprechen.Service.Tests.Grpc;

public sealed class SpeechGrpcServiceCompositionTests
{
    [Fact]
    public async Task ProductionRegistrations_ActivateSpeechServiceAndShareHelpersAcrossScopes()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production
        });
        builder.Configuration["Deepgram:ApiKey"] = "unused-test-key";
        builder.AddSprechenService();

        await using var services = builder.Services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true });
        await using var firstRequest = services.CreateAsyncScope();
        await using var secondRequest = services.CreateAsyncScope();

        var activator = firstRequest.ServiceProvider.GetRequiredService<IGrpcServiceActivator<SpeechGrpcService>>();
        var handle = activator.Create(firstRequest.ServiceProvider);
        await activator.ReleaseAsync(handle);

        Type[] helperTypes =
        [
            typeof(ProviderExceptionToRpcMapper),
            typeof(SpeechSynthesisDiagnosticsEmitter),
            typeof(SpeechToTextTranscriptStreamWriter),
            typeof(TextToSpeechAudioStreamWriter),
            typeof(SpeechToTextEndpoint),
            typeof(SpeechToTextStreamEndpoint),
            typeof(SpeechToConversationStreamEndpoint),
            typeof(TextToSpeechToStreamEndpoint)
        ];

        foreach (var helperType in helperTypes)
        {
            Assert.Same(
                firstRequest.ServiceProvider.GetRequiredService(helperType),
                secondRequest.ServiceProvider.GetRequiredService(helperType));
        }
    }
}
