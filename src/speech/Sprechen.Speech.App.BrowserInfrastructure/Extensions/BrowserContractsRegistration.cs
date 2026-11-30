using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Sprechen.Contracts.ApiClient;

namespace Sprechen.Speech.App.BrowserInfrastructure.Extensions;

internal static class BrowserContractsRegistration
{
    internal static void AddServices(IServiceCollection services)
    {
        services.AddScoped(serviceProvider =>
        {
            var navigationManager = serviceProvider.GetRequiredService<NavigationManager>();
            return new HttpClient { BaseAddress = new Uri(navigationManager.BaseUri, UriKind.Absolute) };
        });
        services.AddContractsApiClient(
            "ContractsHttp",
            (serviceProvider, httpClient) =>
            {
                var navigationManager = serviceProvider.GetRequiredService<NavigationManager>();
                httpClient.BaseAddress = new Uri(navigationManager.BaseUri, UriKind.Absolute);
            });
    }
}
