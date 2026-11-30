using Xunit;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft Formularanzahl und Standardformular in Katalogergebnis und Auswahlereignis.
/// </summary>
[Collection(nameof(MultiFormNavigationStateTests))]
public sealed class MultiFormNavigationApplicationSelectionTests
{
    [Fact]
    public void FormsCatalogDialogResult_Selected_IncludesFormCountAndDefaultForm()
    {
        var result = FormsCatalogDialogResult.Selected(
            applicationId: "sample.application",
            applicationName: "Sample Application",
            formCount: 3,
            defaultFormId: "basic-data");

        Assert.False(result.WasCancelled);
        Assert.Equal("sample.application", result.SelectedApplicationId);
        Assert.Equal("Sample Application", result.SelectedApplicationName);
        Assert.Equal(3, result.FormCount);
        Assert.Equal("basic-data", result.DefaultFormId);
    }

    [Fact]
    public void FormsCatalogDialogResult_Selected_SingleFormAppHasFormCount1()
    {
        var result = FormsCatalogDialogResult.Selected(
            applicationId: "single-form-app",
            applicationName: "Single Form",
            formCount: 1,
            defaultFormId: "main");

        Assert.Equal(1, result.FormCount);
        Assert.Equal("main", result.DefaultFormId);
    }

    [Fact]
    public void FormsCatalogDialogResult_HasMultipleForms_TrueWhenFormCountGreaterThan1()
    {
        var result = FormsCatalogDialogResult.Selected(
            applicationId: "multi-form-app",
            applicationName: "Multi Form",
            formCount: 3,
            defaultFormId: "basic-data");

        Assert.True(result.HasMultipleForms);
    }

    [Fact]
    public void FormsCatalogDialogResult_HasMultipleForms_FalseWhenFormCount1()
    {
        var result = FormsCatalogDialogResult.Selected(
            applicationId: "single-form-app",
            applicationName: "Single Form",
            formCount: 1,
            defaultFormId: "main");

        Assert.False(result.HasMultipleForms);
    }

    [Fact]
    public void FormsCatalogDialogResult_Cancelled_HasNoFormInfo()
    {
        var result = FormsCatalogDialogResult.Cancelled(DialogCancellationReason.UserCancelled);

        Assert.True(result.WasCancelled);
        Assert.Equal(DialogCancellationReason.UserCancelled, result.CancellationReason);
        Assert.Null(result.FormCount);
        Assert.Null(result.DefaultFormId);
        Assert.False(result.HasMultipleForms);
    }

    [Fact]
    public void ApplicationSelectedEvent_SingleForm_HasMultipleFormsFalse()
    {
        var evt = new SpeechAssistantApplicationSelectedEvent("app-id", "App Name", 1, null, null);

        Assert.False(evt.HasMultipleForms);
    }

    [Fact]
    public void ApplicationSelectedEvent_MultipleForms_HasMultipleFormsTrue()
    {
        var evt = new SpeechAssistantApplicationSelectedEvent("app-id", "App Name", 3, "basic-data", null);

        Assert.True(evt.HasMultipleForms);
        Assert.Equal(3, evt.FormCount);
        Assert.Equal("basic-data", evt.DefaultFormId);
    }
}
