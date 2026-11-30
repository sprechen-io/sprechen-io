using Sprechen.Common.Cqrs;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.FormNavigation.NavigationCommandTestsSupport;

internal sealed class NavigationCommandTestContext(
    string[] orderedFieldIds,
    string? currentFocus,
    string[]? invisibleFields = null)
{
    public TestFormState State { get; } = new(orderedFieldIds, currentFocus, invisibleFields);

    public InMemoryEventStore EventStore { get; } = new();

    public string SessionId => "session-1";
}
