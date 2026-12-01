using Sprechen.Forms.Pages;
using Sprechen.Forms.Tests.TestDoubles;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormSurfaces;
using Sprechen.Web.FormSurfaces;

namespace Sprechen.Forms.Tests.Pages;

internal static class IndexModelTestRuntime
{
    internal static IndexModel CreateGermanModel(IndexPageRuntime runtime) =>
        new(runtime) { Language = "de" };

    internal static IndexModel CreateGermanModel(
        IndexPageRuntime runtime,
        string applicationId,
        string? formId = null) =>
        new(runtime) { Language = "de", ApplicationId = applicationId, FormId = formId };

    internal static IndexModel CreateGermanCheckoutModel() =>
        CreateGermanModel(
            CreateRuntime(IndexModelTestData.CreateCatalog(), IndexModelTestData.CreateContract()),
            "sample.checkout");

    internal static IndexModel CreateGermanMultiFormModel(string formId)
    {
        var catalog = IndexModelTestData.CreateCatalogWithMultipleForms();
        var contract = IndexModelTestData.CreateContract("sample.multi", formId);
        return CreateGermanModel(CreateRuntime(catalog, contract), "sample.multi", formId);
    }

    internal static IndexPageRuntime CreateRuntime(
        FormsCatalog catalog,
        Func<string, string, string, CancellationToken, Task<FormContract>>? loadContract = null) =>
        CreateRuntime(_ => Task.FromResult(catalog), loadContract);

    internal static IndexPageRuntime CreateRuntime(
        FormsCatalog catalog,
        FormContract contract,
        Func<FormContract, string, PolitenessLevel, FormSurfaceDefinition>? buildSurface = null) =>
        CreateRuntime(_ => Task.FromResult(catalog), (_, _, _, _) => Task.FromResult(contract), buildSurface);

    internal static IndexPageRuntime CreateRuntime(
        Func<CancellationToken, Task<FormsCatalog>> loadCatalog,
        Func<string, string, string, CancellationToken, Task<FormContract>>? loadContract = null,
        Func<FormContract, string, PolitenessLevel, FormSurfaceDefinition>? buildSurface = null) =>
        new IndexModelTestFactory().CreateRuntime(
            new DelegateFormsCatalogDataClient(loadCatalog),
            new DelegateFormContractDataClient(loadContract ?? ((_, _, _, _) =>
                throw new InvalidOperationException("Should not be called"))),
            new DelegateReferenceFormFieldBuilder(buildSurface ?? ((_, _, _) => CreateReferenceForm())),
            new FormSurfacePresenter());

    internal static FormSurfaceDefinition CreateReferenceForm(params FormSurfaceField[] fields) =>
        new(
            entryFieldGroupId: "entry",
            fieldGroupsById: new Dictionary<string, FormSurfaceFieldGroupInfo>(StringComparer.OrdinalIgnoreCase),
            fields: fields);
}
