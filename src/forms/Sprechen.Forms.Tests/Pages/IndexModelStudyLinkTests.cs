using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Sprechen.Forms.Pages;
using Sprechen.Forms.Routing;
using static Sprechen.Forms.Tests.Pages.IndexModelTestData;
using static Sprechen.Forms.Tests.Pages.IndexModelTestRuntime;

namespace Sprechen.Forms.Tests.Pages;

[Collection(nameof(IndexModelTests))]
public sealed class IndexModelStudyLinkTests
{
    [Fact]
    public async Task OnGetAsync_OperationalProbeUsesMarkedSurveyAndNeverBindsParticipant()
    {
        var model = new IndexModel(CreateRuntime(
            _ => Task.FromResult(CreateStudyCatalog()),
            (_, _, _, _) => Task.FromResult(CreateContract())))
        {
            Language = "de",
            ApplicationId = "sample.other",
            FormId = "arbitrary-form"
        };
        BindStudyLink(model, StudyLinkIdentity.OperationalProbe());

        await model.OnGetAsync(CancellationToken.None);

        Assert.True(model.IsOperationalProbe);
        Assert.False(model.IsStudyLinkRejected);
        Assert.Equal(string.Empty, model.StudyParticipantId);
        Assert.Equal("sample.checkout", model.SelectedApplicationId);
        Assert.Equal("address-demo", model.SelectedFormId);
    }

    [Fact]
    public async Task OnGetAsync_WithStudyParameters_SetsStudyContext()
    {
        var catalog = CreateStudyCatalog();
        var contract = CreateContract();

        var model = new IndexModel(CreateRuntime(catalog, contract))
        {
            Language = "de"
        };
        BindStudyLink(model, StudyLinkIdentity.Accepted("x9jdln"));

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal("x9jdln", model.StudyParticipantId);
        Assert.Equal(string.Empty, model.StudyTaskId);
        Assert.Equal("A", model.StudyCondition);
        Assert.False(model.IsStudyLinkRejected);
    }

    [Fact]
    public async Task OnGetAsync_WithStudyToken_LoadsStudyFormInsteadOfSelection()
    {
        var catalog = CreateStudyCatalog();
        var contract = CreateContract();
        var expectedFields = CreateEmailFields();

        var model = new IndexModel(CreateRuntime(
            catalog,
            contract,
            (_, _, _) => CreateReferenceForm(expectedFields)))
        {
            Language = "de",
            ApplicationId = "sample.other"
        };
        BindStudyLink(model, StudyLinkIdentity.Accepted("x9jdln"));

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal("de", model.SelectedLanguage);
        Assert.Equal("sample.checkout", model.SelectedApplicationId);
        Assert.Equal("address-demo", model.SelectedFormId);
        Assert.NotNull(model.Surface);
        Assert.NotEmpty(model.Surface!.FieldGroups);
        Assert.Equal("x9jdln", model.StudyParticipantId);
        Assert.False(model.IsStudyLinkRejected);
        Assert.Null(model.ErrorCode);
    }

    [Fact]
    public async Task OnGetAsync_WithStudyToken_KeepsRequestedLanguage()
    {
        var catalog = CreateStudyCatalog();
        var contract = CreateContract();
        contract.SupportedLanguages = ["de", "en"];

        var model = new IndexModel(CreateRuntime(
            catalog,
            contract,
            (_, _, _) => CreateReferenceForm(CreateEmailFields())))
        {
            Language = "en"
        };
        BindStudyLink(model, StudyLinkIdentity.Accepted("x9jdln"));

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal("en", model.SelectedLanguage);
        Assert.Equal("sample.checkout", model.SelectedApplicationId);
        Assert.NotNull(model.Surface);
    }

    [Fact]
    public async Task OnGetAsync_WithoutStudyToken_DoesNotBindStudyForm()
    {
        var catalog = CreateStudyCatalog();

        var model = new IndexModel(CreateRuntime(catalog))
        {
            Language = "de"
        };

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal("de", model.SelectedLanguage);
        Assert.Equal(string.Empty, model.SelectedApplicationId);
        Assert.Null(model.Surface);
        Assert.Equal(string.Empty, model.StudyParticipantId);
        Assert.Contains(model.Applications, application => application.Id == "sample.checkout");
        Assert.Contains(model.Applications, application => application.Id == "sample.other");
    }

    [Fact]
    public async Task OnGetAsync_WithoutStudyParameters_DefaultsToEmptyOrA()
    {
        var catalog = CreateCatalog();
        var contract = CreateContract();

        var model = new IndexModel(CreateRuntime(catalog, contract))
        {
            Language = "de",
            ApplicationId = "sample.checkout"
        };

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(string.Empty, model.StudyParticipantId);
        Assert.Equal(string.Empty, model.StudyTaskId);
        Assert.Equal("A", model.StudyCondition);
    }

    [Fact]
    public async Task OnGetAsync_WithRejectedStudyLink_DoesNotLoadSelection()
    {
        var catalog = CreateCatalog();
        var contract = CreateContract();

        var model = new IndexModel(CreateRuntime(catalog, contract))
        {
            Language = "de"
        };
        BindStudyLink(model, StudyLinkIdentity.Rejected("segments"));

        await model.OnGetAsync(CancellationToken.None);

        Assert.True(model.IsStudyLinkRejected);
        Assert.Equal("segments", model.StudyLinkRejectionReason);
        Assert.Empty(model.Applications);
        Assert.Null(model.Surface);
    }

    private static void BindStudyLink(IndexModel model, StudyLinkIdentity identity)
    {
        if (model.PageContext?.HttpContext is null)
        {
            model.PageContext = new PageContext { HttpContext = new DefaultHttpContext() };
        }

        model.HttpContext.Features.Set(identity);
    }
}
