using Sprechen.Forms.Pages;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Xunit;
using static Sprechen.Forms.Tests.Pages.IndexModelTestData;
using static Sprechen.Tests.TestDoubles.CatalogSelectionTestData;

namespace Sprechen.Forms.Tests.Pages;

public sealed class FormsStudyDirectEntryTests
{
    [Fact]
    public void Bind_ReturnsStudyApplicationAndFirstForm()
    {
        var bound = FormsStudyDirectEntry.Bind(CreateStudyCatalog());

        Assert.Equal("sample.checkout", bound.ApplicationId);
        Assert.Equal("address-demo", bound.FormId);
    }

    [Fact]
    public void Bind_OrdersFormsBySequenceThenFormId()
    {
        var catalog = new FormsCatalog
        {
            Applications =
            [
                CreateGermanStudyApplication(
                    CreateGermanStudyForm("zweites", "Zweit", sequence: 2),
                    CreateGermanStudyForm("erstes", "Erst", sequence: 1))
            ]
        };

        var bound = FormsStudyDirectEntry.Bind(catalog);

        Assert.Equal("study.umfrage", bound.ApplicationId);
        Assert.Equal("erstes", bound.FormId);
    }

    [Fact]
    public void Bind_WhenNoStudyApplication_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => FormsStudyDirectEntry.Bind(new FormsCatalog()));
    }

    [Fact]
    public void Bind_WhenTwoStudyApplications_Throws()
    {
        var catalog = new FormsCatalog
        {
            Applications =
            [
                CreateMarkedApplication("a", "form-a"),
                CreateMarkedApplication("b", "form-b")
            ]
        };

        Assert.Throws<InvalidOperationException>(() => FormsStudyDirectEntry.Bind(catalog));
    }

    [Fact]
    public void Bind_WhenStudyApplicationHasNoForm_Throws()
    {
        var catalog = new FormsCatalog
        {
            Applications = [CreateGermanStudyApplication()]
        };

        Assert.Throws<InvalidOperationException>(() => FormsStudyDirectEntry.Bind(catalog));
    }

    private static FormsCatalog CreateStudyCatalog()
    {
        var checkout = CreateCheckoutApplication();
        checkout.Tags = null;
        checkout.IsStudyApplication = true;
        checkout.Forms[0].Sequence = 1;

        return new FormsCatalog
        {
            Applications =
            [
                checkout,
                new ApplicationDescriptor
                {
                    ApplicationId = "sample.other",
                    DisplayName = new LocalizedText { ["de"] = "Andere" },
                    Description = new LocalizedText { ["de"] = "Demo" },
                    SupportedLanguages = ["de"],
                    DefaultLanguage = "de",
                    Forms = [CreateGermanForm("other-form", "Andere")]
                }
            ]
        };
    }

    private static ApplicationDescriptor CreateMarkedApplication(string applicationId, string formId)
    {
        return new ApplicationDescriptor
        {
            ApplicationId = applicationId,
            DisplayName = new LocalizedText { ["de"] = applicationId },
            Description = new LocalizedText { ["de"] = "Demo" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            IsStudyApplication = true,
            Forms = [CreateGermanForm(formId, formId)]
        };
    }
}
