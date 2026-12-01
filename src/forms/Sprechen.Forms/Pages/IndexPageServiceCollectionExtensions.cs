using Sprechen.Forms.Services;

namespace Sprechen.Forms.Pages;

internal static class IndexPageServiceCollectionExtensions
{
    public static void AddFormsIndexPage(this IServiceCollection services)
    {
        services.AddScoped<IFormsCatalogDataClient, FormsCatalogDataClient>();
        services.AddScoped<IMdaFormContractDataClient, MdaFormContractDataClient>();
        services.AddScoped<FormsCatalogLoader>();
        services.AddScoped<IndexPageFormsEndpoint>();
        services.AddScoped(serviceProvider => new IndexPageRuntime(
            serviceProvider.GetRequiredService<IndexPageWorkflow>(),
            serviceProvider.GetRequiredService<IndexPageFormsEndpoint>()));
        services.AddScoped<IndexPageSelectedFormLoader>();
        services.AddScoped<IndexPageWorkflow>();
        services.AddSingleton<FormsNavigationManifestJsonBuilder>();
        services.AddSingleton<FormsNavigationManifestProjector>();
        services.AddSingleton<FormsPageAcceptedLanguageHeaderResolver>();
        services.AddSingleton<FormsPageBrowserLanguageResolver>();
        services.AddSingleton<FormsPageCatalogLanguageFallbackResolver>();
        services.AddSingleton<FormsPageLanguageAvailabilityResolver>();
        services.AddSingleton<FormsPageLanguageCodeNormalizer>();
        services.AddSingleton<FormsPageLanguageResolver>();
        services.AddSingleton<IndexPageApplicationOptionsResolver>();
        services.AddSingleton<IndexPageFormContractTextResolver>();
        services.AddSingleton<IndexPageFormOptionResolver>();
        services.AddSingleton<IndexPageFormsEndpointProjection>();
        services.AddSingleton<IndexPageRequestReader>();
        services.AddSingleton<IndexPageSelectedApplicationResolver>();
        services.AddSingleton<IndexPageSelectedFormLoadErrorMapper>();
        services.AddSingleton<IndexPageSelectedFormProjectionBuilder>();
        services.AddSingleton<IndexPageSelectedFormResolver>();
        services.AddSingleton<IndexPageSelectionResolver>();
    }
}
