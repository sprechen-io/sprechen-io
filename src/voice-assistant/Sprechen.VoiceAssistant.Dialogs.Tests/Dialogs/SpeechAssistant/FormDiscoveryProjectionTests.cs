using System.Collections.Immutable;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormDiscoveryTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormDiscoveryProjectionTests
{
    [Fact]
    public async Task GetDiscoverySnapshot_UsesFieldGroupOrderAndCurrentFieldGroupFields()
    {
        var contract = CreateDiscoveryContract();
        IFormDialogRuntime interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);

        Assert.True(await interpreter.TryNavigateToFieldGroupAsync("address"));

        var discovery = await interpreter.GetDiscoverySnapshotAsync();

        Assert.Equal("address", discovery.CurrentFieldGroupId);
        Assert.Equal("Adresse", discovery.CurrentFieldGroupTitle);

        Assert.Collection(
            discovery.FieldGroups,
            fieldGroup =>
            {
                Assert.Equal("personal", fieldGroup.FieldGroupId);
                Assert.Equal("Persönliche Daten", fieldGroup.Title);
                Assert.Equal(1, fieldGroup.Index);
                Assert.False(fieldGroup.IsCurrent);
            },
            fieldGroup =>
            {
                Assert.Equal("address", fieldGroup.FieldGroupId);
                Assert.Equal("Adresse", fieldGroup.Title);
                Assert.Equal(2, fieldGroup.Index);
                Assert.True(fieldGroup.IsCurrent);
            });

        Assert.Collection(
            discovery.CurrentFieldGroupFields,
            field =>
            {
                Assert.Equal("streetField", field.FieldId);
                Assert.Equal("Straße", field.Label);
                Assert.Equal(1, field.Index);
                Assert.True(field.IsCurrent);
            },
            field =>
            {
                Assert.Equal("houseNumberField", field.FieldId);
                Assert.Equal("Hausnummer", field.Label);
                Assert.Equal(2, field.Index);
                Assert.False(field.IsCurrent);
            });
    }
}
