using System.Text.Json;
using Xunit;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormActionExecutorTestSetup;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormActionExecutorTests))]
public sealed class FormActionExecutorTests
{
    [Fact]
    public void ApplyAction_Speak_AddsPromptIdToList()
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var action = CreateSpeakAction("welcome-prompt");
        var promptIds = new List<string>();

        var changed = executor.ApplyAction(action, promptIds);

        Assert.False(changed); // Die Ansage ändert den Formularzustand nicht.
        Assert.Single(promptIds);
        Assert.Equal("welcome-prompt", promptIds[0]);
    }

    [Fact]
    public void ApplyAction_Speak_MissingPromptId_ReturnsFalse()
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var action = JsonDocument.Parse("""{ "kind": "speak" }""").RootElement;
        var promptIds = new List<string>();

        var changed = executor.ApplyAction(action, promptIds);

        Assert.False(changed);
        Assert.Empty(promptIds);
    }

    [Fact]
    public void ApplyAction_InvalidKind_ReturnsFalse()
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var action = JsonDocument.Parse("""{ "kind": "unknownAction" }""").RootElement;

        var changed = executor.ApplyAction(action, []);

        Assert.False(changed);
    }

    [Fact]
    public void ApplyAction_MissingKind_ReturnsFalse()
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var action = JsonDocument.Parse("""{ "value": true }""").RootElement;

        var changed = executor.ApplyAction(action, []);

        Assert.False(changed);
    }

    [Fact]
    public void ApplyAction_NotObject_ReturnsFalse()
    {
        var state = CreateState();
        var executor = CreateExecutor(state);
        var action = JsonDocument.Parse("\"string\"").RootElement;

        var changed = executor.ApplyAction(action, []);

        Assert.False(changed);
    }

    private static JsonElement CreateSpeakAction(string promptId)
    {
        var json = $$"""
        {
            "kind": "speak",
            "promptId": "{{promptId}}"
        }
        """;
        return JsonDocument.Parse(json).RootElement;
    }
}
