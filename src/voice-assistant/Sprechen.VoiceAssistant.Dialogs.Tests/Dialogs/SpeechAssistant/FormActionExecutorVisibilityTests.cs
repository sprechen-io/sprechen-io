using System.Text.Json;
using Xunit;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormActionExecutorTestSetup;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormActionExecutorTests))]
public sealed class FormActionExecutorVisibilityTests
{
    [Fact]
    public void ApplyAction_SetVisibleField_False_HidesField()
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var action = CreateSetVisibleFieldAction("firstName", false);

        var changed = executor.ApplyAction(action, []);

        Assert.True(changed);
        Assert.False(state.Visibility.IsFieldVisible(FieldId.From("firstName")));
    }

    [Fact]
    public void ApplyAction_SetVisibleField_True_AfterHidden_ShowsField()
    {
        var state = CreateState();
        state.Visibility.SetFieldVisible(FieldId.From("firstName"), false);
        var executor = CreateExecutor(state);
        var action = CreateSetVisibleFieldAction("firstName", true);

        var changed = executor.ApplyAction(action, []);

        Assert.True(changed);
        Assert.True(state.Visibility.IsFieldVisible(FieldId.From("firstName")));
    }

    [Fact]
    public void ApplyAction_SetVisibleField_SameValue_ReturnsFalse()
    {
        var state = CreateState();
        state.Visibility.SetFieldVisible(FieldId.From("firstName"), true);
        var executor = CreateExecutor(state);
        var action = CreateSetVisibleFieldAction("firstName", true);

        var changed = executor.ApplyAction(action, []);

        Assert.False(changed);
    }

    [Fact]
    public void ApplyAction_SetVisibleField_MissingFieldId_ReturnsFalse()
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var action = JsonDocument.Parse("""
        {
            "kind": "setVisible",
            "target": { "kind": "field" },
            "value": true
        }
        """).RootElement;

        var changed = executor.ApplyAction(action, []);

        Assert.False(changed);
    }

    [Fact]
    public void ApplyAction_SetVisibleFieldGroup_False_HidesFieldGroup()
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var action = CreateSetVisibleFieldGroupAction("personalInfo", false);

        var changed = executor.ApplyAction(action, []);

        Assert.True(changed);
        Assert.False(state.Visibility.IsFieldGroupVisible(FieldGroupId.From("personalInfo")));
    }

    [Fact]
    public void ApplyAction_SetVisibleFieldGroup_True_AfterHidden_ShowsFieldGroup()
    {
        var state = CreateState();
        state.Visibility.SetFieldGroupVisible(FieldGroupId.From("personalInfo"), false);
        var executor = CreateExecutor(state);
        var action = CreateSetVisibleFieldGroupAction("personalInfo", true);

        var changed = executor.ApplyAction(action, []);

        Assert.True(changed);
        Assert.True(state.Visibility.IsFieldGroupVisible(FieldGroupId.From("personalInfo")));
    }

    private static JsonElement CreateSetVisibleFieldAction(string fieldId, bool visible)
    {
        var json = $$"""
        {
            "kind": "setVisible",
            "target": { "kind": "field", "fieldId": "{{fieldId}}" },
            "value": {{(visible ? "true" : "false")}}
        }
        """;
        return JsonDocument.Parse(json).RootElement;
    }

    private static JsonElement CreateSetVisibleFieldGroupAction(string fieldGroupId, bool visible)
    {
        var json = $$"""
        {
            "kind": "setVisible",
            "target": { "kind": "fieldGroup", "fieldGroupId": "{{fieldGroupId}}" },
            "value": {{(visible ? "true" : "false")}}
        }
        """;
        return JsonDocument.Parse(json).RootElement;
    }
}
