using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormDialogRuntimeFactoryTests
{
    [Fact]
    public async Task Create_ReturnsRuntimeWithConfiguredContractAndParser()
    {
        var contract = CreateContract();
        var context = CreateContext(contract);
        var factory = new FormDialogRuntimeFactory(new FormTranscriptParser(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver()));

        var runtime = factory.Create(context, "session-1", NullFormRuleLoopGuardFeedback.Instance);

        Assert.IsType<FormInterpreterRuntimeOwner>(runtime);
        Assert.Equal("nameField", (await runtime.GetFocusedFieldAsync()).FieldId);

        var inputResult = await runtime.TryApplyTranscriptAsync("Max");

        Assert.True(inputResult.ValueCaptured);
        Assert.Equal("Max", (await runtime.GetValuesSnapshotAsync())["name"]);
    }

    private static FormContract CreateContract()
        => NameFieldFormTestFixture.CreateContract(formId: "form", fieldId: "nameField");

    private static FormVoiceCommandContext CreateContext(FormContract contract)
        => NameFieldFormTestFixture.CreateContext(
            contract,
            new VoiceDialogSettings(),
            [],
            formDisplayName: "Form",
            formId: "form");
}
