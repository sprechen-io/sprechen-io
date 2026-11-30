using Xunit;

namespace Sprechen.VoiceAssistant.Behavior.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft das ausgewählte Formular im Assistentenzustand.
/// </summary>
[Collection(nameof(MultiFormNavigationStateTests))]
public sealed class MultiFormNavigationStateTests
{
    [Fact]
    public void SpeechAssistantState_Initial_HasNoSelectedFormId()
    {
        var state = SpeechAssistantState.Initial;

        Assert.Null(state.SelectedFormId);
        Assert.False(state.HasSelectedForm);
    }

    [Fact]
    public void SpeechAssistantState_WithSelectedFormId_TracksForm()
    {
        var state = SpeechAssistantState.Initial with
        {
            SelectedApplicationId = "test-app",
            SelectedFormId = "basic-data"
        };

        Assert.Equal("basic-data", state.SelectedFormId);
        Assert.True(state.HasSelectedForm);
    }

    [Fact]
    public void SpeechAssistantState_HasSelectedForm_FalseWhenNull()
    {
        var state = SpeechAssistantState.Initial with
        {
            SelectedApplicationId = "test-app",
            SelectedFormId = null
        };

        Assert.False(state.HasSelectedForm);
    }

    [Fact]
    public void SpeechAssistantState_HasSelectedForm_FalseWhenWhitespace()
    {
        var state = SpeechAssistantState.Initial with
        {
            SelectedApplicationId = "test-app",
            SelectedFormId = "   "
        };

        Assert.False(state.HasSelectedForm);
    }
}
