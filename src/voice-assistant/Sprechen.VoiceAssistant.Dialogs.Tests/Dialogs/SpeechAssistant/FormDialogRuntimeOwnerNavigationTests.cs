using System.Collections.Immutable;
using System.Text.Json;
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
        var interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);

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
        var interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);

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

        Assert.Equal("field1", (await interpreter.GetFocusedFieldAsync()).FieldId);
        Assert.True(await interpreter.TryMoveFocusNextAsync());
        Assert.Equal("field2", (await interpreter.GetFocusedFieldAsync()).FieldId);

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

        Assert.True(await interpreter.TryMoveFocusNextAsync());
        Assert.True(await interpreter.TryMoveFocusBackAsync());
        Assert.Equal("field1", (await interpreter.GetFocusedFieldAsync()).FieldId);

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

        Assert.True(await interpreter.TryNavigateToFieldGroupAsync("section2"));
        Assert.Equal("field2", (await interpreter.GetFocusedFieldAsync()).FieldId);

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
        var stringValueType = JsonDocument.Parse("{\"kind\":\"string\"}").RootElement;

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "test-app",
            FormId = FormId.From("test-form"),
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("root"),
            StrictLocalization = true,
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("value1"),
                    Name = "value1",
                    ValueType = stringValueType
                },
                new VariableDefinition
                {
                    VariableId = VariableId.From("value2"),
                    Name = "value2",
                    ValueType = stringValueType
                },
                new VariableDefinition
                {
                    VariableId = VariableId.From("value3"),
                    Name = "value3",
                    ValueType = stringValueType
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("field1"),
                    VariableId = VariableId.From("value1"),
                    Label = new LocalizedText { ["de"] = "Erstes Feld" },
                    Editability = FieldEditability.UserEditable
                },
                new FieldDefinition
                {
                    FieldId = FieldId.From("field2"),
                    VariableId = VariableId.From("value2"),
                    Label = new LocalizedText { ["de"] = "Zweites Feld" },
                    Editability = FieldEditability.UserEditable
                },
                new FieldDefinition
                {
                    FieldId = FieldId.From("field3"),
                    VariableId = VariableId.From("value3"),
                    Label = new LocalizedText { ["de"] = "Drittes Feld" },
                    Editability = FieldEditability.UserEditable
                }
            ],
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
