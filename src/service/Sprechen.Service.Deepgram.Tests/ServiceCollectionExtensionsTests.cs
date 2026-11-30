using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

using Sprechen.Service.Core;
using Sprechen.Service.Deepgram.Services;

using static Sprechen.Service.Deepgram.Tests.DeepgramRegistrationTestConfiguration;

namespace Sprechen.Service.Deepgram.Tests;

public sealed class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddDeepgramSpeech_WhenGlobalEndpointConfigured_ThrowsOnOptionsAccess()
    {
        using var provider = BuildProvider(CreateConfiguration(GlobalEndpoint));

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<DeepgramOptions>>().Value);
    }

    [Fact]
    public void AddDeepgramSpeech_WhenGlobalTtsEndpointConfiguredWithExplicitOptOut_DoesNotThrowOnOptionsAccess()
    {
        var configuration = CreateConfiguration(settings:
        [
            ("Deepgram:TtsEndpoint", GlobalEndpoint),
            ("Deepgram:TtsAllowNonEuEndpoint", "true")
        ]);
        using var provider = BuildProvider(configuration);

        _ = provider.GetRequiredService<IOptions<DeepgramOptions>>().Value;
    }

    [Fact]
    public void AddDeepgramSpeech_WhenGlobalTtsEndpointConfiguredWithoutOptOut_ThrowsOnOptionsAccess()
    {
        using var provider = BuildProvider(CreateConfiguration(settings: [("Deepgram:TtsEndpoint", GlobalEndpoint)]));

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<DeepgramOptions>>().Value);
    }

    [Fact]
    public void AddDeepgramSpeech_WhenEndpointContainsPath_ThrowsOnOptionsAccess()
    {
        using var provider = BuildProvider(CreateConfiguration("https://api.eu.deepgram.com/v1/listen"));

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<DeepgramOptions>>().Value);
    }

    [Fact]
    public void AddDeepgramSpeech_WhenProviderSelectedAndSampleRateIsNotNumeric_ThrowsOnOptionsAccess()
    {
        var configuration = CreateConfiguration(settings:
        [
            ("Language:SttProvider", "Deepgram"),
            ("Language:TtsProvider", "Deepgram"),
            ("Deepgram:TtsEndpoint", EuEndpoint),
            ("Deepgram:TtsSampleRateHz", "not-a-number")
        ]);
        using var provider = BuildProvider(configuration);

        Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<IOptions<DeepgramOptions>>().Value);
    }

    [Fact]
    public void AddDeepgramSpeech_RegistersDeepgramAdapterAsConversationalOwner()
    {
        using var provider = BuildProviderWithDeepgramAdapter();

        var resolved = provider.GetRequiredService<IConversationalSpeechToTextProvider>();
        var adapter = provider.GetRequiredService<DeepgramSpeechToTextAdapter>();

        Assert.IsType<DeepgramSpeechToTextAdapter>(resolved);
        Assert.Same(adapter, resolved);
    }

    [Fact]
    public void AddDeepgramSpeech_ResolvesSpeechToTextProviderToPrerecordedBackedAdapter()
    {
        using var provider = BuildProviderWithDeepgramAdapter();

        var sttProvider = provider.GetRequiredService<ISpeechToTextProvider>();

        Assert.IsType<DeepgramSpeechToTextAdapter>(sttProvider);

        var prerecordedClient = provider.GetRequiredService<DeepgramPrerecordedTranscriptionClient>();

        Assert.NotNull(prerecordedClient);
        Assert.Same(prerecordedClient, provider.GetRequiredService<DeepgramPrerecordedTranscriptionClient>());
    }

    private static ServiceProvider BuildProviderWithDeepgramAdapter()
    {
        var configuration = CreateConfiguration(settings:
        [
            ("Language:SttProvider", "Deepgram"),
            ("Language:TtsProvider", "Deepgram"),
            ("SupportedLanguages:DefaultIsoCode", "de"),
            ("SupportedLanguages:IsoCodes:0", "de"),
            ("SupportedLanguages:IsoCodes:1", "en"),
            ("Deepgram:TtsEndpoint", EuEndpoint)
        ]);
        return BuildProvider(configuration, addLogging: true);
    }

    private static ServiceProvider BuildProvider(IConfiguration configuration, bool addLogging = false)
    {
        var services = new ServiceCollection();
        if (addLogging)
        {
            services.AddLogging();
        }

        services.AddLanguageCore(configuration);
        services.AddDeepgramSpeech(configuration);
        return services.BuildServiceProvider();
    }
}
