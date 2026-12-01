using Microsoft.Extensions.Configuration;
using Sprechen.Forms.Extensions;
using Xunit;

namespace Sprechen.Forms.Tests.Extensions;

public sealed class FormsHostEndpointPortResolverTests
{
    [Fact]
    public void Resolve_WhenConfigurationIsMissing_ReturnsDefaults()
    {
        var ports = ResolveWithoutConfigurationOverrides();

        AssertPorts(ports, application: 8100, health: 8101, httpsDevelopment: 55312);
    }

    [Fact]
    public void Resolve_WhenConfigurationOverridesArePresent_ReturnsConfiguredPorts()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [FormsHostEndpointPortResolver.ApplicationPortKey] = "0",
                [FormsHostEndpointPortResolver.HealthPortKey] = "10081",
                [FormsHostEndpointPortResolver.HttpsDevelopmentPortKey] = "10082"
            })
            .Build();

        var ports = FormsHostEndpointPortResolver.Resolve(configuration);

        AssertPorts(ports, application: 0, health: 10081, httpsDevelopment: 10082);
    }

    [Fact]
    public void Resolve_WhenEnvironmentOverridesArePresent_ReturnsConfiguredPorts()
    {
        Environment.SetEnvironmentVariable(FormsHostEndpointPortResolver.ApplicationPortEnvironmentVariable, "0");
        Environment.SetEnvironmentVariable(FormsHostEndpointPortResolver.HealthPortEnvironmentVariable, "10091");
        Environment.SetEnvironmentVariable(FormsHostEndpointPortResolver.HttpsDevelopmentPortEnvironmentVariable, "10092");

        try
        {
            var ports = ResolveWithoutConfigurationOverrides();

            AssertPorts(ports, application: 0, health: 10091, httpsDevelopment: 10092);
        }
        finally
        {
            Environment.SetEnvironmentVariable(FormsHostEndpointPortResolver.ApplicationPortEnvironmentVariable, null);
            Environment.SetEnvironmentVariable(FormsHostEndpointPortResolver.HealthPortEnvironmentVariable, null);
            Environment.SetEnvironmentVariable(FormsHostEndpointPortResolver.HttpsDevelopmentPortEnvironmentVariable, null);
        }
    }

    private static FormsHostEndpointPorts ResolveWithoutConfigurationOverrides() =>
        FormsHostEndpointPortResolver.Resolve(new ConfigurationBuilder().Build());

    private static void AssertPorts(FormsHostEndpointPorts ports, int application, int health, int httpsDevelopment)
    {
        Assert.Equal(application, ports.ApplicationPort);
        Assert.Equal(health, ports.HealthPort);
        Assert.Equal(httpsDevelopment, ports.HttpsDevelopmentPort);
    }
}
