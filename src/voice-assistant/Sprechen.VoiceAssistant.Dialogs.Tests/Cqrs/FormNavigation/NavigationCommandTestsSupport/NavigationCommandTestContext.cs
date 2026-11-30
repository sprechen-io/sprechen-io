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
}
