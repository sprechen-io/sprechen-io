using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Xunit;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormDialogTextResolverTests))]
public sealed class FormDialogFieldLabelTests
{
    [Fact]
    public void TryResolveFieldLabel_MatchingVariableId_ReturnsLabel()
    {
        var contract = CreateContractWithField("firstName", new LocalizedText { ["de"] = "Vorname", ["en"] = "First Name" });

        var result = FormDialogTextResolver.TryResolveFieldLabel(contract, "firstName", "de");

        Assert.Equal("Vorname", result);
    }

    [Fact]
    public void TryResolveFieldLabel_EnglishFallback_ReturnsEnglishLabel()
    {
        var contract = CreateContractWithField("firstName", new LocalizedText { ["en"] = "First Name" });

        var result = FormDialogTextResolver.TryResolveFieldLabel(contract, "firstName", "de");

        Assert.Equal("First Name", result);
    }

    [Fact]
    public void TryResolveFieldLabel_NoMatchingVariable_ReturnsNull()
    {
        var contract = CreateContractWithField("firstName", new LocalizedText { ["de"] = "Vorname" });

        var result = FormDialogTextResolver.TryResolveFieldLabel(contract, "lastName", "de");

        Assert.Null(result);
    }

    [Fact]
    public void TryResolveFieldLabel_NullContract_ReturnsNull()
    {
        var result = FormDialogTextResolver.TryResolveFieldLabel(null!, "firstName", "de");

        Assert.Null(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void TryResolveFieldLabel_InvalidVariableId_ReturnsNull(string? variableId)
    {
        var contract = CreateContractWithField("firstName", new LocalizedText { ["de"] = "Vorname" });

        var result = FormDialogTextResolver.TryResolveFieldLabel(contract, variableId!, "de");

        Assert.Null(result);
    }


    private static FormContract CreateContractWithField(string variableId, LocalizedText label)
    {
        return new FormContract
        {
            ApplicationId = "test-app",
            FormId = FormId.From("test-form"),
            ContractVersion = "1.0.0",
            DefaultLanguage = "en",
            Fields = [new FieldDefinition { FieldId = FieldId.From(variableId), VariableId = VariableId.From(variableId), Label = label }],
            FieldGroups = [new FieldGroupDefinition { FieldGroupId = FieldGroupId.From("main") }],
            Variables = [new VariableDefinition { VariableId = VariableId.From(variableId) }]
        };
    }

    private static FormContract CreateContract(string appId, string formId, string version)
    {
        return new FormContract
        {
            ApplicationId = appId,
            FormId = string.IsNullOrWhiteSpace(formId) ? default : FormId.From(formId),
            ContractVersion = version,
            DefaultLanguage = "en",
            Fields = [],
            FieldGroups = [],
            Variables = []
        };
    }
}
