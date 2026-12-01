using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;
using static Sprechen.Forms.Tests.Services.ReferenceFormFieldBuilderTestData;

namespace Sprechen.Forms.Tests.Services;

[Collection(nameof(ReferenceFormFieldBuilderTests))]
public sealed class ReferenceFormFieldBuilderInputTypeTests
{
    [Fact]
    public void BuildFields_WhenMultilinePreferred_RendersTextareaForText()
    {
        var contract = CreateContract();
        contract.Variables.Add(CreateVariable("commentVar", "comment", """{"kind":"string"}"""));
        var commentField = CreateEditableField("comment", "commentVar", "Kommentar");
        commentField.PresentationHints = new FieldPresentationHints { MultilinePreferred = true };
        contract.Fields.Add(commentField);
        contract.FieldGroups[0].Members.Add(CreateFieldMember("comment"));

        var fields = ProjectFields(contract);
        var comment = fields.Single(field => string.Equals(field.FieldId, "comment", StringComparison.OrdinalIgnoreCase));

        Assert.Equal("textarea", comment.InputType);
    }

    [Theory]
    [InlineData("email", "email")]
    [InlineData("phone", "tel")]
    [InlineData("date", "date")]
    [InlineData("number", "number")]
    [InlineData("unknown", "text")]
    public void BuildFields_MapsFormatHintToInputType(string formatHint, string expectedInputType)
    {
        var contract = CreateContractWithEmailValueType(
            $$$"""{"kind":"string","formatHint":"{{{formatHint}}}"}""",
            semanticTag: null);

        var fields = ProjectFields(contract);

        Assert.Equal(expectedInputType, fields[0].InputType);
    }

    [Fact]
    public void BuildFields_WithBooleanValueType_ReturnsSelect()
    {
        var contract = CreateContract();

        var fields = ProjectFields(contract);
        var newsletter = fields.Single(field => string.Equals(field.FieldId, "newsletter", StringComparison.OrdinalIgnoreCase));

        Assert.Equal("select", newsletter.InputType);
        Assert.Equal("boolean", newsletter.ValueTypeKind);
        Assert.False(newsletter.CodeStyle);
        Assert.NotNull(newsletter.Options);
    }

    [Fact]
    public void BuildFields_WithContactEmailSemanticTag_ReturnsEmail()
    {
        var contract = CreateContractWithEmailValueType("""{"kind":"string"}""", semanticTag: "contact.email");

        var fields = ProjectFields(contract);

        Assert.Equal("email", fields[0].InputType);
    }

    [Fact]
    public void BuildFields_WithoutVariableId_ReturnsText()
    {
        var contract = CreateContract();
        contract.Fields[0].VariableId = default;

        var fields = ProjectFields(contract);

        Assert.Equal("text", fields[0].InputType);
    }

    [Fact]
    public void BuildFields_WithNonObjectValueType_ReturnsText()
    {
        var contract = CreateContractWithEmailValueType("\"string\"", semanticTag: null);

        var fields = ProjectFields(contract);

        Assert.Equal("text", fields[0].InputType);
    }
}
