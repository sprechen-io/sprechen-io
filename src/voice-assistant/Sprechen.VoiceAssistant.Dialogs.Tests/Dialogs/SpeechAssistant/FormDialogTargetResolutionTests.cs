using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Xunit;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormDialogTextResolverTests))]
public sealed class FormDialogTargetResolutionTests
{
    [Fact]
    public void ResolveForm_MatchingFormId_ReturnsForm()
    {
        var app = CreateNumberedFormPair();

        var result = FormDialogTextResolver.ResolveForm(app, "form2");

        Assert.NotNull(result);
        Assert.Equal("form2", result.FormId);
    }

    [Fact]
    public void ResolveForm_NullFormId_ReturnsFirstForm()
    {
        var app = CreateNumberedFormPair();

        var result = FormDialogTextResolver.ResolveForm(app, null);

        Assert.NotNull(result);
        Assert.Equal("form1", result.FormId);
    }

    [Fact]
    public void ResolveForm_NoMatchingForm_ReturnsNull()
    {
        var app = CreateApplicationWithForms(("form1", "Form 1"));

        var result = FormDialogTextResolver.ResolveForm(app, "nonexistent");

        Assert.Null(result);
    }

    [Fact]
    public void ResolveForm_NullApplication_ReturnsNull()
    {
        var result = FormDialogTextResolver.ResolveForm(null!, "form1");

        Assert.Null(result);
    }


    [Fact]
    public void TryResolveFormByArgument_ByNumber_ReturnsCorrectForm()
    {
        var (app, orderedForms) = CreateOrderedFormCandidates(
            ("form1", "First Form"),
            ("form2", "Second Form"));

        var success = FormDialogTextResolver.TryResolveFormByArgument(
            app, orderedForms, "en", "2", out var form, out var name);

        Assert.True(success);
        Assert.NotNull(form);
        Assert.Equal("form2", form.FormId);
        Assert.Equal("Second Form", name);
    }

    [Fact]
    public void TryResolveFormByArgument_ByName_ReturnsCorrectForm()
    {
        var (app, orderedForms) = CreateOrderedFormCandidates(
            ("form1", "First Form"),
            ("form2", "Second Form"));

        var success = FormDialogTextResolver.TryResolveFormByArgument(
            app, orderedForms, "en", "second", out var form, out var name);

        Assert.True(success);
        Assert.NotNull(form);
        Assert.Equal("form2", form.FormId);
    }

    [Fact]
    public void TryResolveFormByArgument_InvalidNumber_ReturnsFalse()
    {
        var (app, orderedForms) = CreateOrderedFormCandidates(("form1", "First Form"));

        var success = FormDialogTextResolver.TryResolveFormByArgument(
            app, orderedForms, "en", "5", out var form, out var name);

        Assert.False(success);
        Assert.Null(form);
    }

    [Fact]
    public void TryResolveFormByArgument_NoMatch_ReturnsFalse()
    {
        var (app, orderedForms) = CreateOrderedFormCandidates(("form1", "First Form"));

        var success = FormDialogTextResolver.TryResolveFormByArgument(
            app, orderedForms, "en", "nonexistent", out var form, out var name);

        Assert.False(success);
        Assert.Null(form);
    }

    [Fact]
    public void TryResolveFormByArgument_PunctuationOnly_ReturnsFalse()
    {
        var (app, orderedForms) = CreateOrderedFormCandidates(("form1", "First Form"));

        var success = FormDialogTextResolver.TryResolveFormByArgument(
            app, orderedForms, "en", "...", out var form, out var name);

        Assert.False(success);
        Assert.Null(form);
        Assert.Null(name);
    }

    private static ApplicationDescriptor CreateNumberedFormPair() =>
        CreateApplicationWithForms(("form1", "Form 1"), ("form2", "Form 2"));

    private static (ApplicationDescriptor Application, List<FormDescriptor> OrderedForms) CreateOrderedFormCandidates(
        params (string formId, string name)[] forms)
    {
        var application = CreateApplicationWithForms(forms);
        return (application, application.Forms.ToList());
    }

    private static ApplicationDescriptor CreateApplicationWithForms(params (string formId, string name)[] forms)
    {
        return new ApplicationDescriptor
        {
            ApplicationId = "test-app",
            DefaultLanguage = "en",
            SupportedLanguages = ["en"],
            Forms = forms.Select(f => new FormDescriptor
            {
                FormId = FormId.From(f.formId),
                DisplayName = new LocalizedText { ["en"] = f.name }
            }).ToList()
        };
    }
}
