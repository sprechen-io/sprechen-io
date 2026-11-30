using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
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
        IFormDialogRuntime interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);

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
        IFormDialogRuntime interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);

        var result = await interpreter.TryApplyTranscriptAsync("ja");

        Assert.True(result.ValueCaptured);
        Assert.Empty(result.Violations);

        Assert.True(await interpreter.TryMoveFocusNextAsync());
        Assert.Equal("shippingStreetField", (await interpreter.GetFocusedFieldAsync()).FieldId);
    }

    [Fact]
    public async Task TryMoveFocusNext_RecordsFocusMovedEventUnderSessionId()
    {
        var interpreter = CreateNavigationInterpreter("session-next");
        IFormDialogRuntime runtime = interpreter;

        Assert.Equal("field1", (await runtime.GetFocusedFieldAsync()).FieldId);
        Assert.True(await runtime.TryMoveFocusNextAsync());
        Assert.Equal("field2", (await runtime.GetFocusedFieldAsync()).FieldId);

        var eventStore = Assert.IsType<InMemoryEventStore>(interpreter.Composition.EventStore);
        var events = await eventStore.GetEventsAsync("session-next");

        var focusEvent = Assert.IsType<FocusMovedEvent>(Assert.Single(events));
        Assert.Equal("field1", focusEvent.PreviousFieldId);
        Assert.Equal("field2", focusEvent.NewFieldId);
        Assert.Equal(FocusMovedReason.Next, focusEvent.Reason);
    }

    [Fact]
    public async Task TryMoveFocusBack_RecordsFocusMovedEventUnderSessionId()
    {
        var interpreter = CreateNavigationInterpreter("session-back");
        IFormDialogRuntime runtime = interpreter;

        Assert.True(await runtime.TryMoveFocusNextAsync());
        Assert.True(await runtime.TryMoveFocusBackAsync());
        Assert.Equal("field1", (await runtime.GetFocusedFieldAsync()).FieldId);

        var eventStore = Assert.IsType<InMemoryEventStore>(interpreter.Composition.EventStore);
        var events = await eventStore.GetEventsAsync("session-back");

        Assert.Equal(2, events.Length);
        var backEvent = Assert.IsType<FocusMovedEvent>(events[1]);
        Assert.Equal("field2", backEvent.PreviousFieldId);
        Assert.Equal("field1", backEvent.NewFieldId);
        Assert.Equal(FocusMovedReason.Back, backEvent.Reason);
    }

    [Fact]
    public async Task TryNavigateToFieldGroup_RecordsFieldGroupNavigatedEventUnderSessionId()
    {
        var interpreter = CreateNavigationInterpreter("session-field-group");
        IFormDialogRuntime runtime = interpreter;

        Assert.True(await runtime.TryNavigateToFieldGroupAsync("section2"));
        Assert.Equal("field2", (await runtime.GetFocusedFieldAsync()).FieldId);

        var eventStore = Assert.IsType<InMemoryEventStore>(interpreter.Composition.EventStore);
        var events = await eventStore.GetEventsAsync("session-field-group");

        var fieldGroupEvent = Assert.IsType<FieldGroupNavigatedEvent>(Assert.Single(events));
        Assert.Equal("root", fieldGroupEvent.PreviousFieldGroupId);
        Assert.Equal("section2", fieldGroupEvent.NewFieldGroupId);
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

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "test-app",
            FormId = FormId.From("test-form"),
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("root"),
            StrictLocalization = true,
            Variables = [first.Variable, second.Variable, third.Variable],
            Fields = [first.Field, second.Field, third.Field],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("root"),
                    Title = new LocalizedText { ["de"] = "Root" },
                    Members =
                    [
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("field1") },
                        new FieldGroupMember { Kind = MemberKinds.FieldGroup, FieldGroupId = FieldGroupId.From("section2") }
                    ]
                },
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("section2"),
                    Title = new LocalizedText { ["de"] = "Unterbereich" },
                    Members =
                    [
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("field2") },
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("field3") }
                    ]
                }
            ]
        };
    }
}
