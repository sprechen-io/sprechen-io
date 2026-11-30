using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormNavigation;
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
        var context = new NavigationCommandTestContext(["field1", "field2", "field3"], currentFocus: "field1");
        var handler = new NavigateNextCommandHandler(context.State, context.EventStore);

        var result = await handler.HandleAsync(new NavigateNextCommand(context.SessionId));

        Assert.True(result.Success);
        Assert.Equal("field2", context.State.CurrentFocusedFieldId);
    }

    [Fact]
    public async Task HandleAsync_AtLastField_ReturnsFalse()
    {
        var context = new NavigationCommandTestContext(["field1", "field2"], currentFocus: "field2");
        var handler = new NavigateNextCommandHandler(context.State, context.EventStore);

        var result = await handler.HandleAsync(new NavigateNextCommand(context.SessionId));

        Assert.False(result.Success);
        Assert.Equal("field2", context.State.CurrentFocusedFieldId);
    }

    [Fact]
    public async Task HandleAsync_NoFocus_ReturnsFalse()
    {
        var context = new NavigationCommandTestContext(["field1", "field2"], currentFocus: null);
        var handler = new NavigateNextCommandHandler(context.State, context.EventStore);

        var result = await handler.HandleAsync(new NavigateNextCommand(context.SessionId));

        Assert.False(result.Success);
    }

    [Fact]
    public async Task HandleAsync_SkipsInvisibleFields()
    {
        var context = new NavigationCommandTestContext(["field1", "field2", "field3"], currentFocus: "field1", invisibleFields: ["field2"]);
        var handler = new NavigateNextCommandHandler(context.State, context.EventStore);

        var result = await handler.HandleAsync(new NavigateNextCommand(context.SessionId));

        Assert.True(result.Success);
        Assert.Equal("field3", context.State.CurrentFocusedFieldId);
    }

    [Fact]
    public async Task HandleAsync_Success_RecordsFocusMovedEvent()
    {
        var context = new NavigationCommandTestContext(["field1", "field2"], currentFocus: "field1");
        var handler = new NavigateNextCommandHandler(context.State, context.EventStore);

        await handler.HandleAsync(new NavigateNextCommand(context.SessionId));

        var events = await context.EventStore.GetEventsAsync(context.SessionId);
        Assert.Single(events);
        var focusEvent = Assert.IsType<FocusMovedEvent>(events[0]);
        Assert.Equal("field1", focusEvent.PreviousFieldId);
        Assert.Equal("field2", focusEvent.NewFieldId);
        Assert.Equal(FocusMovedReason.Next, focusEvent.Reason);
    }

    [Fact]
    public async Task HandleAsync_Failure_DoesNotRecordEvent()
    {
        var context = new NavigationCommandTestContext(["field1"], currentFocus: "field1");
        var handler = new NavigateNextCommandHandler(context.State, context.EventStore);

        await handler.HandleAsync(new NavigateNextCommand(context.SessionId));

        var events = await context.EventStore.GetEventsAsync(context.SessionId);
        Assert.Empty(events);
    }

    #endregion

}



