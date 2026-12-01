using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using ReferenceFormField = Sprechen.Mda.Contracts.V1.FormSurfaces.FormSurfaceField;
using static Sprechen.Tests.TestDoubles.CatalogSelectionTestData;

namespace Sprechen.Forms.Tests.Pages;

internal static class IndexModelTestData
{
    internal static FormsCatalog CreateCatalog() =>
        CreateCatalog(
            CreateCheckoutApplication(),
            new ApplicationDescriptor
            {
                ApplicationId = "sample.english-only",
                DisplayName = new LocalizedText { ["en"] = "English app" },
                Description = new LocalizedText { ["en"] = "Demo" },
                Tags = ["sample"],
                SupportedLanguages = ["en"],
                DefaultLanguage = "en",
                Forms = [CreateForm("demo", new LocalizedText { ["en"] = "Demo" }, new LocalizedText { ["en"] = "Demo" })]
            });

    internal static FormsCatalog CreateStudyCatalog() =>
        CreateCatalog(
            new ApplicationDescriptor
            {
                ApplicationId = "sample.checkout",
                DisplayName = new LocalizedText { ["de"] = "Checkout", ["en"] = "Checkout" },
                Description = new LocalizedText { ["de"] = "Demo", ["en"] = "Demo" },
                Tags = ["sample"],
                SupportedLanguages = ["de", "en"],
                DefaultLanguage = "de",
                IsStudyApplication = true,
                Forms =
                [
                    CreateForm(
                        "address-demo",
                        new LocalizedText { ["de"] = "Adresse", ["en"] = "Address" },
                        new LocalizedText { ["de"] = "Demo", ["en"] = "Demo" })
                ]
            },
            CreateGermanApplication("sample.other", "Andere", CreateGermanForm("other-form", "Andere")));

    internal static FormsCatalog CreateCatalogWithMultipleForms() =>
        CreateCatalog(CreateMultiFormApplication("Multi-Form"));

    internal static FormsCatalog CreateCatalog(params ApplicationDescriptor[] applications) =>
        new()
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            Applications = [.. applications]
        };

    internal static ApplicationDescriptor CreateMultiFormApplication(string displayName) =>
        CreateGermanApplication(
            "sample.multi",
            displayName,
            CreateGermanForm("form1", "Form 1"),
            CreateGermanForm("form2", "Form 2"));

    internal static ApplicationDescriptor CreateGermanApplication(
        string applicationId,
        string displayName,
        params FormDescriptor[] forms) =>
        new()
        {
            ApplicationId = applicationId,
            DisplayName = new LocalizedText { ["de"] = displayName },
            Description = new LocalizedText { ["de"] = "Demo" },
            Tags = ["sample"],
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            Forms = [.. forms]
        };

    internal static FormDescriptor CreateGermanForm(string formId, string displayName) =>
        CreateForm(formId, new LocalizedText { ["de"] = displayName }, new LocalizedText { ["de"] = "Demo" });

    private static FormDescriptor CreateForm(string formId, LocalizedText displayName, LocalizedText description) =>
        new()
        {
            FormId = FormId.From(formId),
            DisplayName = displayName,
            Description = description,
            LatestContractVersion = "1",
            AvailableContractVersions = ["1"]
        };

    internal static FormContract CreateContract(string applicationId = "sample.checkout", string formId = "address-demo") =>
        new()
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = applicationId,
            FormId = FormId.From(formId),
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            EntryFieldGroupId = FieldGroupId.From("entry"),
            StrictLocalization = false
        };

    internal static FormContract CreateCheckoutContractWithHtmlProjectionProfile(string? profile)
    {
        var contract = CreateContract();
        if (profile is not null)
        {
            contract.Projections = new ContractProjections { Html = new HtmlProjection { Profile = profile } };
        }

        return contract;
    }

    internal static ReferenceFormField[] CreateEmailFields() =>
        [
            new ReferenceFormField(
                fieldId: "email",
                fieldGroupId: "entry",
                label: "E-Mail",
                valueTypeKind: "string",
                codeStyle: false,
                inputType: "email",
                required: true,
                isUserEditable: true,
                helpText: null,
                placeholder: null)
        ];
}
