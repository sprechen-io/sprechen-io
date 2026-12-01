using Sprechen.Common.Cqrs;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.FormNavigation.NavigationCommandTestsSupport;

internal sealed class NavigationCommandTestContext(
    string[] orderedFieldIds,
    string? currentFocus,
    string[]? invisibleFields = null)
{
    public static NavigationCommandTestContext WithTwoFields(string? currentFocus)
        => new(["field1", "field2"], currentFocus);

    public static NavigationCommandTestContext WithThreeFields(string currentFocus)
        => new(["field1", "field2", "field3"], currentFocus);

    public static NavigationCommandTestContext WithUnavailableMiddleField(string currentFocus)
        => new(["field1", "field2", "field3"], currentFocus, invisibleFields: ["field2"]);

    public TestFormState State { get; } = new(orderedFieldIds, currentFocus, invisibleFields);

    public InMemoryEventStore EventStore { get; } = new();

    public string SessionId => "session-1";

    internal Task<NavigationResult> NavigateNextAsync()
        => new NavigateNextCommandHandler(State, EventStore).HandleAsync(new NavigateNextCommand(SessionId));

    internal Task<NavigationResult> NavigateBackAsync()
        => new NavigateBackCommandHandler(State, EventStore).HandleAsync(new NavigateBackCommand(SessionId));

    internal async Task AssertFocusMovedAsync(string previousFieldId, string newFieldId, FocusMovedReason reason)
    {
        var events = await EventStore.GetEventsAsync(SessionId);
        Assert.Single(events);
        var focusEvent = Assert.IsType<FocusMovedEvent>(events[0]);
        Assert.Equal(previousFieldId, focusEvent.PreviousFieldId);
        Assert.Equal(newFieldId, focusEvent.NewFieldId);
        Assert.Equal(reason, focusEvent.Reason);
    }
}
