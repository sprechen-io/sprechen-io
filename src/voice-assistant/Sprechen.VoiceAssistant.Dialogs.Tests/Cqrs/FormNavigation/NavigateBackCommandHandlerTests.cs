using Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.FormNavigation.NavigationCommandTestsSupport;
using Xunit;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormNavigation.Events;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.FormNavigation;

public sealed class NavigateBackCommandHandlerTests
{
    #region Navigate Back Tests

    [Theory]
    [InlineData("field3", "field2")]
    [InlineData("field2", "field1")]
    public async Task HandleAsync_WithAvailablePreviousField_MovesBack(string initialField, string expectedField)
    {
        var context = NavigationCommandTestContext.WithThreeFields(currentFocus: initialField);

        var result = await context.NavigateBackAsync();

        Assert.True(result.Success);
        Assert.Equal(expectedField, context.State.CurrentFocusedFieldId);
    }

    [Fact]
    public async Task HandleAsync_AtFirstField_ReturnsFalse()
    {
        var context = NavigationCommandTestContext.WithTwoFields(currentFocus: "field1");

        var result = await context.NavigateBackAsync();

        Assert.False(result.Success);
        Assert.Equal("field1", context.State.CurrentFocusedFieldId);
    }

    [Fact]
    public async Task HandleAsync_NoFocus_ReturnsFalse()
    {
        var context = NavigationCommandTestContext.WithTwoFields(currentFocus: null);

        var result = await context.NavigateBackAsync();

        Assert.False(result.Success);
    }

    [Fact]
    public async Task HandleAsync_SkipsInvisibleFields()
    {
        var context = NavigationCommandTestContext.WithUnavailableMiddleField(currentFocus: "field3");

        var result = await context.NavigateBackAsync();

        Assert.True(result.Success);
        Assert.Equal("field1", context.State.CurrentFocusedFieldId);
    }

    [Fact]
    public async Task HandleAsync_Success_RecordsFocusMovedEvent()
    {
        var context = NavigationCommandTestContext.WithTwoFields(currentFocus: "field2");

        await context.NavigateBackAsync();

        await context.AssertFocusMovedAsync("field2", "field1", FocusMovedReason.Back);
    }

    #endregion

}



