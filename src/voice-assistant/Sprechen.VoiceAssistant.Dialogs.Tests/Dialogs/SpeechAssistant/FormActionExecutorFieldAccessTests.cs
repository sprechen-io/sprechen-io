using System.Text.Json;
using Xunit;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormActionExecutorTestSetup;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormActionExecutorTests))]
public sealed class FormActionExecutorFieldAccessTests
{
    [Fact]
    public void ApplyAction_SetEnabled_True_EnablesField()
    {
        var state = CreateState();
        state.FieldAccess.SetFieldEnabled(FieldId.From("email"), false);
        var executor = CreateExecutor(state);
        var action = CreateSetEnabledAction("email", true);

        var changed = executor.ApplyAction(action, []);

        Assert.True(changed);
        Assert.True(state.FieldAccess.IsFieldEnabled(FieldId.From("email")));
    }

    [Fact]
    public void ApplyAction_SetEnabled_False_DisablesField()
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var action = CreateSetEnabledAction("email", false);

        var changed = executor.ApplyAction(action, []);

        Assert.True(changed);
        Assert.False(state.FieldAccess.IsFieldEnabled(FieldId.From("email")));
    }

    [Fact]
    public void ApplyAction_SetEnabled_SameValue_ReturnsFalse()
    {
        var state = CreateState();
        state.FieldAccess.SetFieldEnabled(FieldId.From("email"), true);
        var executor = CreateExecutor(state);
        var action = CreateSetEnabledAction("email", true);

        var changed = executor.ApplyAction(action, []);

        Assert.False(changed);
    }

    [Fact]
    public void ApplyAction_SetReadOnly_True_SetsFieldReadOnly()
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var action = CreateSetReadOnlyAction("computed", true);

        var changed = executor.ApplyAction(action, []);

        Assert.True(changed);
        Assert.True(state.FieldAccess.IsFieldReadOnly(FieldId.From("computed")));
    }

    [Fact]
    public void ApplyAction_SetReadOnly_False_SetsFieldEditable()
    {
        var state = CreateState();
        state.FieldAccess.SetFieldReadOnly(FieldId.From("computed"), true);
        var executor = CreateExecutor(state);
        var action = CreateSetReadOnlyAction("computed", false);

        var changed = executor.ApplyAction(action, []);

        Assert.True(changed);
        Assert.False(state.FieldAccess.IsFieldReadOnly(FieldId.From("computed")));
    }

    private static JsonElement CreateSetEnabledAction(string fieldId, bool enabled)
    {
        var json = $$"""
        {
            "kind": "setEnabled",
            "fieldId": "{{fieldId}}",
            "value": {{(enabled ? "true" : "false")}}
        }
        """;
        return JsonDocument.Parse(json).RootElement;
    }

    private static JsonElement CreateSetReadOnlyAction(string fieldId, bool readOnly)
    {
        var json = $$"""
        {
            "kind": "setReadOnly",
            "fieldId": "{{fieldId}}",
            "value": {{(readOnly ? "true" : "false")}}
        }
        """;
        return JsonDocument.Parse(json).RootElement;
    }
}
