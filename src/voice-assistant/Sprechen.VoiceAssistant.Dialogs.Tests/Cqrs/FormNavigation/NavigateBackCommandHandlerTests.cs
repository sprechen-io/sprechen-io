using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormNavigation;
using Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.FormNavigation.NavigationCommandTestsSupport;
using Xunit;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormNavigation.Events;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.FormNavigation;

public sealed class NavigateBackCommandHandlerTests
{
    #region Navigate Back Tests

    [Fact]
    public async Task HandleAsync_WithAvailablePreviousField_MovesBack()
    {
        var context = NavigationCommandTestContext.WithThreeFields(currentFocus: "field3");
        var handler = new NavigateBackCommandHandler(context.State, context.EventStore);

        var result = await handler.HandleAsync(new NavigateBackCommand(context.SessionId));

        Assert.True(result.Success);
        Assert.Equal("field2", context.State.CurrentFocusedFieldId);
    }

    [Fact]
    public async Task HandleAsync_AtFirstField_ReturnsFalse()
    {
        var context = NavigationCommandTestContext.WithTwoFields(currentFocus: "field1");
        var handler = new NavigateBackCommandHandler(context.State, context.EventStore);

        var result = await handler.HandleAsync(new NavigateBackCommand(context.SessionId));

        Assert.False(result.Success);
        Assert.Equal("field1", context.State.CurrentFocusedFieldId);
    }

    [Fact]
    public async Task HandleAsync_NoFocus_ReturnsFalse()
    {
        var context = NavigationCommandTestContext.WithTwoFields(currentFocus: null);
        var handler = new NavigateBackCommandHandler(context.State, context.EventStore);

        var result = await handler.HandleAsync(new NavigateBackCommand(context.SessionId));

        Assert.False(result.Success);
    }

    [Fact]
    public async Task HandleAsync_SkipsInvisibleFields()
    {
        var context = NavigationCommandTestContext.WithUnavailableMiddleField(currentFocus: "field3");
        var handler = new NavigateBackCommandHandler(context.State, context.EventStore);

        var result = await handler.HandleAsync(new NavigateBackCommand(context.SessionId));

        Assert.True(result.Success);
        Assert.Equal("field1", context.State.CurrentFocusedFieldId);
    }

    [Fact]
    public async Task HandleAsync_Success_RecordsFocusMovedEvent()
    {
        var context = NavigationCommandTestContext.WithTwoFields(currentFocus: "field2");
        var handler = new NavigateBackCommandHandler(context.State, context.EventStore);

        await handler.HandleAsync(new NavigateBackCommand(context.SessionId));

        var events = await context.EventStore.GetEventsAsync(context.SessionId);
        Assert.Single(events);
        var focusEvent = Assert.IsType<FocusMovedEvent>(events[0]);
        Assert.Equal("field2", focusEvent.PreviousFieldId);
        Assert.Equal("field1", focusEvent.NewFieldId);
        Assert.Equal(FocusMovedReason.Back, focusEvent.Reason);
    }

    #endregion

}



