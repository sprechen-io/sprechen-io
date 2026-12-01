using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormDialogRuntimeContractFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection("Form dialog runtime owner")]
public sealed class FormDialogRuntimeOwnerNavigationTests
{
    [Fact]
    public async Task TryMoveFocusNext_WhenSectionHiddenByRule_SkipsHiddenFields()
    {
        var contract = CreateVisibilityContract();
        var interpreter = CreateUnseededRuntime(contract);

        Assert.Equal("shippingDifferentField", (await interpreter.GetFocusedFieldAsync()).FieldId);

        var result = await interpreter.TryApplyTranscriptAsync("nein");

        Assert.True(result.ValueCaptured);
        Assert.Empty(result.Violations);

        Assert.False(await interpreter.TryMoveFocusNextAsync());
    }

    [Fact]
    public async Task TryMoveFocusNext_WhenSectionVisibleByRule_AllowsNavigatingIntoSection()
    {
        var contract = CreateVisibilityContract();
        var interpreter = CreateUnseededRuntime(contract);

        var result = await interpreter.TryApplyTranscriptAsync("ja");

        Assert.True(result.ValueCaptured);
        Assert.Empty(result.Violations);

        Assert.True(await interpreter.TryMoveFocusNextAsync());
        Assert.Equal("shippingStreetField", (await interpreter.GetFocusedFieldAsync()).FieldId);
    }

    [Fact]
    public async Task TryMoveFocusNext_RecordsFocusMovedEventUnderSessionId()
    {
        const string sessionId = "session-next";
        var interpreter = CreateNavigationInterpreter(sessionId);
        IFormDialogRuntime runtime = interpreter;

        Assert.Equal("field1", (await runtime.GetFocusedFieldAsync()).FieldId);
        Assert.True(await runtime.TryMoveFocusNextAsync());
        Assert.Equal("field2", (await runtime.GetFocusedFieldAsync()).FieldId);

        var events = await ReadEventsAsync(interpreter, sessionId);

        var focusEvent = Assert.IsType<FocusMovedEvent>(Assert.Single(events));
        Assert.Equal("field1", focusEvent.PreviousFieldId);
        Assert.Equal("field2", focusEvent.NewFieldId);
        Assert.Equal(FocusMovedReason.Next, focusEvent.Reason);
    }

    [Fact]
    public async Task TryMoveFocusBack_RecordsFocusMovedEventUnderSessionId()
    {
        const string sessionId = "session-back";
        var interpreter = CreateNavigationInterpreter(sessionId);
        IFormDialogRuntime runtime = interpreter;

        Assert.True(await runtime.TryMoveFocusNextAsync());
        Assert.True(await runtime.TryMoveFocusBackAsync());
        Assert.Equal("field1", (await runtime.GetFocusedFieldAsync()).FieldId);

        var events = await ReadEventsAsync(interpreter, sessionId);

        Assert.Equal(2, events.Length);
        var backEvent = Assert.IsType<FocusMovedEvent>(events[1]);
        Assert.Equal("field2", backEvent.PreviousFieldId);
        Assert.Equal("field1", backEvent.NewFieldId);
        Assert.Equal(FocusMovedReason.Back, backEvent.Reason);
    }

    [Fact]
    public async Task TryNavigateToFieldGroup_RecordsFieldGroupNavigatedEventUnderSessionId()
    {
        const string sessionId = "session-field-group";
        var interpreter = CreateNavigationInterpreter(sessionId);
        IFormDialogRuntime runtime = interpreter;

        Assert.True(await runtime.TryNavigateToFieldGroupAsync("section2"));
        Assert.Equal("field2", (await runtime.GetFocusedFieldAsync()).FieldId);

        var events = await ReadEventsAsync(interpreter, sessionId);

        var fieldGroupEvent = Assert.IsType<FieldGroupNavigatedEvent>(Assert.Single(events));
        Assert.Equal("root", fieldGroupEvent.PreviousFieldGroupId);
        Assert.Equal("section2", fieldGroupEvent.NewFieldGroupId);
    }

    private static Task<ImmutableArray<IDomainEvent>> ReadEventsAsync(FormInterpreterRuntimeOwner interpreter, string sessionId)
    {
        var eventStore = Assert.IsType<InMemoryEventStore>(interpreter.Composition.EventStore);
        return eventStore.GetEventsAsync(sessionId);
    }

    private static FormInterpreterRuntimeOwner CreateNavigationInterpreter(string sessionId)
    {
        return new FormInterpreterRuntimeOwner(
            CreateNavigationContract(),
            "de",
            ImmutableDictionary<string, string>.Empty,
            new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver()),
            PolitenessLevel.Formal,
            sessionId);
    }

    private static FormContract CreateNavigationContract()
    {
        var stringFields = new GermanStringFieldFactory();
        var first = stringFields.Create(FieldId.From("field1"), VariableId.From("value1"), "Erstes Feld");
        var second = stringFields.Create(FieldId.From("field2"), VariableId.From("value2"), "Zweites Feld");
        var third = stringFields.Create(FieldId.From("field3"), VariableId.From("value3"), "Drittes Feld");

        var section = GermanFormTestBuilder.CreateGroup("section2", "Unterbereich", "field2", "field3");
        return CreateSectionedContract(
            applicationId: "test-app",
            formId: "test-form",
            variables: [first.Variable, second.Variable, third.Variable],
            fields: [first.Field, second.Field, third.Field],
            entryGroup: CreateEntryGroup("root", "Root", first.Field.FieldId, section.FieldGroupId),
            section: section);
    }
}
