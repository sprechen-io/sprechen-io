using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Sprechen.Service.Deepgram.Tests;

/// <summary>
/// Prüft die Registrierung der Deepgram-Startvalidierung abhängig von der konfigurierten Anbieterauswahl.
/// </summary>
public sealed class DeepgramSelectionAwareBindTests
{
    [Fact]
    public void AddDeepgramSpeech_WhenDeepgramSelected_WiresValidateOnStart()
    {
        var services = RegisterDeepgramSpeech("Deepgram");

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IStartupValidator));
    }

    [Fact]
    public void AddDeepgramSpeech_WhenProviderSectionAbsent_WiresValidateOnStartByDefault()
    {
        var services = RegisterDeepgramSpeech();

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IStartupValidator));
    }

    [Fact]
    public void AddDeepgramSpeech_WhenNonDeepgramProviderSelected_DoesNotWireValidateOnStart()
    {
        // Der synthetische Enumwert 99 prüft nur die Auswahlbedingung; er bezeichnet keinen implementierten Anbieter.
        var services = RegisterDeepgramSpeech("99");

        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(IStartupValidator));
    }

    private static IServiceCollection RegisterDeepgramSpeech(string? provider = null)
    {
        var configuration = provider is null
            ? DeepgramRegistrationTestConfiguration.CreateConfiguration()
            : DeepgramRegistrationTestConfiguration.CreateConfiguration(settings:
            [
                ("Language:SttProvider", provider),
                ("Language:TtsProvider", provider)
            ]);

        var services = new ServiceCollection();
        services.AddDeepgramSpeech(configuration);
        return services;
    }
}
