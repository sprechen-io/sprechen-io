using Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.FormNavigation.NavigationCommandTestsSupport;
using Xunit;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormNavigation.Events;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.FormNavigation;

public sealed class NavigateNextCommandHandlerTests
{
    #region Navigate Next Tests

    [Fact]
    public async Task HandleAsync_WithAvailableNextField_MovesToNext()
    {
        var context = NavigationCommandTestContext.WithThreeFields(currentFocus: "field1");

        var result = await context.NavigateNextAsync();

        Assert.True(result.Success);
        Assert.Equal("field2", context.State.CurrentFocusedFieldId);
    }

    [Theory]
    [InlineData("field2")]
    [InlineData("field3")]
    public async Task HandleAsync_AtLastField_ReturnsFalse(string fieldId)
    {
        var context = fieldId == "field2"
            ? NavigationCommandTestContext.WithTwoFields(currentFocus: fieldId)
            : NavigationCommandTestContext.WithThreeFields(currentFocus: fieldId);

        var result = await context.NavigateNextAsync();

        Assert.False(result.Success);
        Assert.Equal(fieldId, context.State.CurrentFocusedFieldId);
    }

    [Fact]
    public async Task HandleAsync_NoFocus_ReturnsFalse()
    {
        var context = NavigationCommandTestContext.WithTwoFields(currentFocus: null);

        var result = await context.NavigateNextAsync();

        Assert.False(result.Success);
    }

    [Fact]
    public async Task HandleAsync_SkipsInvisibleFields()
    {
        var context = NavigationCommandTestContext.WithUnavailableMiddleField(currentFocus: "field1");

        var result = await context.NavigateNextAsync();

        Assert.True(result.Success);
        Assert.Equal("field3", context.State.CurrentFocusedFieldId);
    }

    [Fact]
    public async Task HandleAsync_Success_RecordsFocusMovedEvent()
    {
        var context = NavigationCommandTestContext.WithTwoFields(currentFocus: "field1");

        await context.NavigateNextAsync();

        await context.AssertFocusMovedAsync("field1", "field2", FocusMovedReason.Next);
    }

    [Fact]
    public async Task HandleAsync_Failure_DoesNotRecordEvent()
    {
        var context = new NavigationCommandTestContext(["field1"], currentFocus: "field1");

        await context.NavigateNextAsync();

        var events = await context.EventStore.GetEventsAsync(context.SessionId);
        Assert.Empty(events);
    }

    #endregion

}



