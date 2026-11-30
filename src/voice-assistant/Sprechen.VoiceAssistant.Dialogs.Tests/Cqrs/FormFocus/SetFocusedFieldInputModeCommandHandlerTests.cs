using System.Text.Json;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.Infrastructure;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormFocus;
using Xunit;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.FormFocus;

public sealed class SetFocusedFieldInputModeCommandHandlerTests
{
    [Fact]
    public async Task HandleAsync_NoFocusedField_ReturnsFalse()
    {
        var store = FormMutableStateStoreTestFactory.Create();
        var handler = CreateHandler(store);

        var result = await handler.HandleAsync(new SetFocusedFieldInputModeCommand("voice"));

        Assert.False(result);
    }

    [Fact]
    public async Task HandleAsync_FocusedFieldAndKnownMode_StoresOverride()
    {
        var store = FormMutableStateStoreTestFactory.Create();
        store.SetFocusedField(FieldId.From("field1"));
        var handler = CreateHandler(store);

        var result = await handler.HandleAsync(new SetFocusedFieldInputModeCommand("voice"));

        Assert.True(result);
        Assert.True(store.FieldInputModeOverrides.ContainsKey(FieldId.From("field1")));
        Assert.Equal("voice", store.FieldInputModeOverrides[FieldId.From("field1")]);
    }

    [Fact]
    public async Task HandleAsync_UnknownMode_ReturnsFalse()
    {
        var store = FormMutableStateStoreTestFactory.Create();
        store.SetFocusedField(FieldId.From("field1"));
        var handler = CreateHandler(store);

        var result = await handler.HandleAsync(new SetFocusedFieldInputModeCommand("totally-not-a-mode"));

        Assert.False(result);
        Assert.False(store.FieldInputModeOverrides.ContainsKey(FieldId.From("field1")));
    }

    [Fact]
    public async Task HandleAsync_ModeUnsupportedForFieldType_ReturnsFalseAndPreservesOverride()
    {
        // Für ein boolesches Feld wird der Buchstabiermodus abgelehnt.
        // Die zuvor eingestellte Tastatureingabe bleibt erhalten.
        var store = FormMutableStateStoreTestFactory.Create();
        store.SetFocusedField(FieldId.From("field1"));
        store.SetFieldInputModeOverride(FieldId.From("field1"), InputModes.Keyboard);
        var handler = CreateHandler(store, """{"kind":"boolean"}""");

        var result = await handler.HandleAsync(new SetFocusedFieldInputModeCommand("spelling"));

        Assert.False(result);
        Assert.Equal("keyboard", store.FieldInputModeOverrides[FieldId.From("field1")]);
    }

    private static SetFocusedFieldInputModeCommandHandler CreateHandler(
        FormMutableStateStore store,
        string valueTypeJson = """{"kind":"string"}""")
        => new(
            store,
            CreateDefinitionState(valueTypeJson),
            new FormFieldInputModeAvailabilityPolicy(
                store,
                CreateDefinitionState(valueTypeJson).EffectivePoliciesByVariableId));

    private static FormDialogDefinitionState CreateDefinitionState(string valueTypeJson)
        => SingleFieldDefinitionStateTestFactory.Create(
            fieldId: "field1",
            fieldGroupId: "group1",
            new VariableDefinition
            {
                VariableId = VariableId.From("variable1"),
                Name = "variable1",
                ValueType = JsonDocument.Parse(valueTypeJson).RootElement
            });
}
