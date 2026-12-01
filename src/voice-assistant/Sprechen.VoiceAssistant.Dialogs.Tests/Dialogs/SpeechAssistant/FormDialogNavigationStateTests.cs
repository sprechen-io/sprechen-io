using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.Infrastructure;
using Xunit;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormDialogNavigationStateTests
{
    [Fact]
    public void NavigatorState_UsesDefinitionAndMutableFocusState()
    {
        var mutableState = FormMutableStateStoreTestFactory.Create();
        var state = new FormDialogNavigationState(CreateDefinitionState(), mutableState);
        var navigatorState = (IFormNavigatorState)state;

        Assert.True(navigatorState.IsKnownField(FieldId.From("field1")));
        Assert.True(navigatorState.IsKnownFieldGroup(FieldGroupId.From("group1")));
        Assert.Equal("group1", navigatorState.GetFieldGroupId(FieldId.From("field1")));
        Assert.True(navigatorState.TryGetFieldIndex(FieldId.From("field1"), out var index));
        Assert.Equal(0, index);

        navigatorState.SetCurrentFocus(FieldId.From("field1"));

        Assert.Equal("field1", mutableState.FocusedFieldId?.Value);
        Assert.Equal("field1", navigatorState.CurrentFocusedFieldId?.Value);
    }

    [Fact]
    public void NavigatorState_FailsFastWhenServiceBackedMethodRunsBeforeBinding()
    {
        var state = new FormDialogNavigationState(CreateDefinitionState(), FormMutableStateStoreTestFactory.Create());
        var navigatorState = (IFormNavigatorState)state;

        var exception = Assert.Throws<InvalidOperationException>(() => navigatorState.IsFieldInputAvailable(FieldId.From("field1")));

        Assert.Contains("not bound", exception.Message, StringComparison.Ordinal);
    }

    private static FormDialogDefinitionState CreateDefinitionState()
        => SingleFieldDefinitionStateTestFactory.Create(
            fieldId: "field1",
            fieldGroupId: "group1",
            new VariableDefinition
            {
                VariableId = VariableId.From("variable1"),
                Name = "variable1"
            });
}
