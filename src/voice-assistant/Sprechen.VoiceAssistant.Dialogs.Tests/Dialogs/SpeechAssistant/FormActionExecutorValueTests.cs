using System.Text.Json;
using Xunit;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormActionExecutorTestSetup;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormActionExecutorTests))]
public sealed class FormActionExecutorValueTests
{
    [Fact]
    public void ApplyAction_SetValue_String_SetsVariableValue()
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var action = CreateSetValueAction("greeting", "\"Hello\"");

        var changed = executor.ApplyAction(action, []);

        Assert.True(changed);
        Assert.Equal("Hello", state.Variables.GetVariableValue("greeting"));
    }

    [Fact]
    public void ApplyAction_SetValue_Integer_SetsVariableValue()
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var action = CreateSetValueAction("count", "42");

        var changed = executor.ApplyAction(action, []);

        Assert.True(changed);
        Assert.Equal("42", state.Variables.GetVariableValue("count"));
    }

    [Fact]
    public void ApplyAction_SetValue_Boolean_SetsVariableValue()
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var action = CreateSetValueAction("agreed", "true");

        var changed = executor.ApplyAction(action, []);

        Assert.True(changed);
        Assert.Equal("true", state.Variables.GetVariableValue("agreed"));
    }

    [Fact]
    public void ApplyAction_SetValue_SameValue_ReturnsFalse()
    {
        var state = CreateState();
        state.Variables.SetVariableValue(VariableId.From("greeting"), "Hello");
        var executor = CreateExecutor(state);
        var action = CreateSetValueAction("greeting", "\"Hello\"");

        var changed = executor.ApplyAction(action, []);

        Assert.False(changed);
    }

    [Fact]
    public void ApplyAction_ClearValue_RemovesVariable()
    {
        var state = CreateState();
        state.Variables.SetVariableValue(VariableId.From("temp"), "value");
        var executor = CreateExecutor(state);
        var action = CreateClearValueAction("temp");

        var changed = executor.ApplyAction(action, []);

        Assert.True(changed);
        Assert.Null(state.Variables.GetVariableValue("temp"));
    }

    [Fact]
    public void ApplyAction_ClearValue_NonExistent_ReturnsFalse()
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var action = CreateClearValueAction("nonexistent");

        var changed = executor.ApplyAction(action, []);

        Assert.False(changed);
    }

    [Fact]
    public void ApplyAction_CopyValue_CopiesSourceToTarget()
    {
        var state = CreateState();
        state.Variables.SetVariableValue(VariableId.From("source"), "original");
        var executor = CreateExecutor(state);
        var action = CreateCopyValueAction("source", "target");

        var changed = executor.ApplyAction(action, []);

        Assert.True(changed);
        Assert.Equal("original", state.Variables.GetVariableValue("target"));
    }

    [Fact]
    public void ApplyAction_CopyValue_SourceNotExists_ReturnsFalse()
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var action = CreateCopyValueAction("nonexistent", "target");

        var changed = executor.ApplyAction(action, []);

        Assert.False(changed);
    }

    [Fact]
    public void ApplyAction_CopyValue_SameValue_ReturnsFalse()
    {
        var state = CreateState();
        state.Variables.SetVariableValue(VariableId.From("source"), "value");
        state.Variables.SetVariableValue(VariableId.From("target"), "value");
        var executor = CreateExecutor(state);
        var action = CreateCopyValueAction("source", "target");

        var changed = executor.ApplyAction(action, []);

        Assert.False(changed);
    }

    private static JsonElement CreateSetValueAction(string variableId, string valueJson)
    {
        var json = $$"""
        {
            "kind": "setValue",
            "variableId": "{{variableId}}",
            "value": {{valueJson}}
        }
        """;
        return JsonDocument.Parse(json).RootElement;
    }

    private static JsonElement CreateClearValueAction(string variableId)
    {
        var json = $$"""
        {
            "kind": "clearValue",
            "variableId": "{{variableId}}"
        }
        """;
        return JsonDocument.Parse(json).RootElement;
    }

    private static JsonElement CreateCopyValueAction(string fromVariableId, string toVariableId)
    {
        var json = $$"""
        {
            "kind": "copyValue",
            "fromVariableId": "{{fromVariableId}}",
            "toVariableId": "{{toVariableId}}"
        }
        """;
        return JsonDocument.Parse(json).RootElement;
    }
}
