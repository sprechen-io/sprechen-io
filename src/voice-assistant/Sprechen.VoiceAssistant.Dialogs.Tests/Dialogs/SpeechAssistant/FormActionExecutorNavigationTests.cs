using System.Text.Json;
using Xunit;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormActionExecutorTestSetup;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormActionExecutorTests))]
public sealed class FormActionExecutorNavigationTests
{
    [Fact]
    public void ApplyAction_NavigateToFieldGroup_CallsStateMethod()
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var action = CreateNavigateToFieldGroupAction("section1");
        var prompts = new List<string>();

        var result = executor.ApplyAction(action, prompts);

        Assert.True(result);
        Assert.Equal("section1", state.Navigation.LastNavigatedFieldGroupId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ApplyAction_NavigateToFieldGroup_InvalidFieldGroupId_ReturnsFalse(string fieldGroupId)
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var json = $$"""{"kind": "navigateToFieldGroup", "fieldGroupId": "{{fieldGroupId}}"}""";
        var action = JsonDocument.Parse(json).RootElement;
        var prompts = new List<string>();

        var result = executor.ApplyAction(action, prompts);

        Assert.False(result);
        Assert.Null(state.Navigation.LastNavigatedFieldGroupId);
    }

    [Fact]
    public void ApplyAction_NavigateToFieldGroup_MissingFieldGroupId_ReturnsFalse()
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var action = JsonDocument.Parse("""{"kind": "navigateToFieldGroup"}""").RootElement;
        var prompts = new List<string>();

        var result = executor.ApplyAction(action, prompts);

        Assert.False(result);
    }

    [Fact]
    public void ApplyAction_FocusField_CallsStateMethod()
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var action = CreateFocusFieldAction("field1");
        var prompts = new List<string>();

        var result = executor.ApplyAction(action, prompts);

        Assert.True(result);
        Assert.Equal("field1", state.Navigation.LastFocusedFieldId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ApplyAction_FocusField_InvalidFieldId_ReturnsFalse(string fieldId)
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var json = $$"""{"kind": "focusField", "fieldId": "{{fieldId}}"}""";
        var action = JsonDocument.Parse(json).RootElement;
        var prompts = new List<string>();

        var result = executor.ApplyAction(action, prompts);

        Assert.False(result);
        Assert.Null(state.Navigation.LastFocusedFieldId);
    }

    [Fact]
    public void ApplyAction_FocusField_MissingFieldId_ReturnsFalse()
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var action = JsonDocument.Parse("""{"kind": "focusField"}""").RootElement;
        var prompts = new List<string>();

        var result = executor.ApplyAction(action, prompts);

        Assert.False(result);
    }

    private static JsonElement CreateNavigateToFieldGroupAction(string fieldGroupId) =>
        JsonDocument.Parse($$"""{"kind": "navigateToFieldGroup", "fieldGroupId": "{{fieldGroupId}}"}""").RootElement;

    private static JsonElement CreateFocusFieldAction(string fieldId) =>
        JsonDocument.Parse($$"""{"kind": "focusField", "fieldId": "{{fieldId}}"}""").RootElement;
}
