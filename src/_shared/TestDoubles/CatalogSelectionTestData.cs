using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Sprechen.Contracts.ApiClient;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.Tests.TestDoubles;

internal static class CatalogSelectionTestData
{
    private const string CatalogSelectionDialogId = "sample.catalog.selection";
    private const string SelectionDialogVersion = "5";
    private const string CatalogProfileId = "sample.catalog.default";
    private const string CatalogProfileVersion = "1";

    internal static FormsCatalogDocument CreateCatalogDocument(bool includeSampleTag)
    {
        return new FormsCatalogDocument
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            GeneratedAt = "2026-01-01T00:00:00Z",
            SelectionDialog = new ApplicationSelectionDialogReference
            {
                SelectionDialogId = CatalogSelectionDialogId,
                ModelVersion = SelectionDialogVersion
            },
            SelectionDialogProfile = new ApplicationSelectionDialogProfileReference
            {
                ProfileId = CatalogProfileId,
                ProfileVersion = CatalogProfileVersion
            },
            Applications = [CreateCheckoutApplicationDocument(includeSampleTag)]
        };
    }

    internal static ApplicationDescriptor CreateCheckoutApplication()
    {
        var application = CreateCheckoutApplicationDocument(includeSampleTag: true);
        return new ApplicationDescriptor
        {
            ApplicationId = application.ApplicationId,
            DisplayName = application.DisplayName,
            Description = application.Description,
            Tags = application.Tags,
            SupportedLanguages = application.SupportedLanguages,
            DefaultLanguage = application.DefaultLanguage,
            Forms = application.Forms
        };
    }

    internal static ApplicationDescriptor CreateGermanStudyApplication(params FormDescriptor[] forms)
    {
        return new ApplicationDescriptor
        {
            ApplicationId = "study.umfrage",
            DisplayName = new LocalizedText { ["de"] = "Umfrage" },
            Description = new LocalizedText { ["de"] = "Studie" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            IsStudyApplication = true,
            Forms = [.. forms]
        };
    }

    internal static FormDescriptor CreateGermanStudyForm(string formId, string displayName, int sequence)
    {
        return new FormDescriptor
        {
            FormId = FormId.From(formId),
            DisplayName = new LocalizedText { ["de"] = displayName },
            Description = new LocalizedText { ["de"] = "Form" },
            LatestContractVersion = "1",
            AvailableContractVersions = ["1"],
            Sequence = sequence
        };
    }

    private static ApplicationDescriptorDocument CreateCheckoutApplicationDocument(bool includeSampleTag)
    {
        return new ApplicationDescriptorDocument
        {
            ApplicationId = "sample.checkout",
            DisplayName = new LocalizedText { ["de"] = "Checkout" },
            Description = new LocalizedText { ["de"] = "Demo" },
            Tags = includeSampleTag ? ["sample"] : null,
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            Forms =
            [
                new FormDescriptor
                {
                    FormId = FormId.From("address-demo"),
                    DisplayName = new LocalizedText { ["de"] = "Adresse" },
                    Description = new LocalizedText { ["de"] = "Demo" },
                    LatestContractVersion = "1",
                    AvailableContractVersions = ["1"]
                }
            ]
        };
    }

    internal static ApplicationSelectionDialog CreateSelectionDialog()
    {
        return new ApplicationSelectionDialog
        {
            SchemaVersion = "1",
            ModelVersion = SelectionDialogVersion,
            SelectionDialogId = CatalogSelectionDialogId,
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = false,
            Prompts =
            [
                new CatalogVoicePrompt
                {
                    PromptId = "catalog.app.help",
                    Text = new LocalizedText { ["de"] = "Hilfe." }
                },
                new CatalogVoicePrompt
                {
                    PromptId = ApplicationSelectionRequiredPromptId.AppConfirmationRepeat,
                    Text = new LocalizedText { ["de"] = "Bitte sagen Sie ja oder nein." }
                },
                new CatalogVoicePrompt
                {
                    PromptId = ApplicationSelectionRequiredPromptId.FormConfirmationRepeat,
                    Text = new LocalizedText { ["de"] = "Bitte sagen Sie ja oder nein." }
                },
                new CatalogVoicePrompt
                {
                    PromptId = ApplicationSelectionRequiredPromptId.AppReListen,
                    Text = new LocalizedText { ["de"] = "Verstanden. Ich höre weiter zu." }
                },
                new CatalogVoicePrompt
                {
                    PromptId = ApplicationSelectionRequiredPromptId.FormReListen,
                    Text = new LocalizedText { ["de"] = "Verstanden. Ich höre weiter zu." }
                }
            ],
            Intents =
            [
                new CatalogVoiceIntent
                {
                    IntentId = CatalogVoiceIntentId.Help,
                    MatchMode = CatalogVoiceIntentMatchMode.Phrase,
                    Utterances = [new LocalizedText { ["de"] = "hilfe" }]
                }
            ],
            NumberWords =
            [
                new CatalogVoiceNumberWord
                {
                    Value = 1,
                    Utterances = [new LocalizedText { ["de"] = "eins" }]
                }
            ]
        };
    }

    internal static ApplicationSelectionDialogProfile CreateApplicationSelectionDialogProfile()
    {
        return new ApplicationSelectionDialogProfile
        {
            SchemaVersion = "1",
            ProfileVersion = CatalogProfileVersion,
            ProfileId = CatalogProfileId,
            MaxRetries = 3
        };
    }
}

internal sealed class ContractsApiClientTestFixture : IDisposable
{
    private readonly ServiceProvider _provider;
    private readonly IServiceScope _scope;

    internal ContractsApiClientTestFixture(HttpMessageHandler handler)
    {
        var services = new ServiceCollection();
        services.AddContractsApiClient(
            "ContractsHttp",
            (_, httpClient) => httpClient.BaseAddress = new Uri("https://contracts.test", UriKind.Absolute));
        services
            .AddHttpClient("ContractsHttp")
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        _provider = services.BuildServiceProvider(validateScopes: true);
        _scope = _provider.CreateScope();
    }

    internal TClient GetClient<TClient>() where TClient : notnull =>
        _scope.ServiceProvider.GetRequiredService<TClient>();

    public void Dispose()
    {
        try
        {
            _scope.Dispose();
        }
        finally
        {
            _provider.Dispose();
        }
    }

    internal static MemoryStream SerializeToStream<T>(T value)
    {
        return new MemoryStream(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value)));
    }
}
