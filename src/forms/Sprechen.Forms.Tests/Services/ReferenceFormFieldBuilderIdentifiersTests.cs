using Sprechen.Mda.Contracts.V1.Identifiers;
using Xunit;
using static Sprechen.Forms.Tests.Services.ReferenceFormFieldBuilderTestData;

namespace Sprechen.Forms.Tests.Services;

[Collection(nameof(ReferenceFormFieldBuilderTests))]
public sealed class ReferenceFormFieldBuilderIdentifiersTests
{
    [Fact]
    public void BuildFields_WithNullVariable_SkipsVariable()
    {
        var contract = CreateContract();
        contract.Variables = [null!, contract.Variables[0], contract.Variables[1]];

        var fields = ProjectFields(contract);

        Assert.Equal(2, fields.Count);
    }

    [Fact]
    public void BuildFields_WithDuplicateVariableIds_FailsClosed()
    {
        var contract = CreateContract();
        contract.Variables =
        [
            CreateVariable("emailVar", "email1", """{"kind":"string","formatHint":"email"}"""),
            CreateVariable("emailVar", "email2", """{"kind":"string","formatHint":"phone"}"""),
            contract.Variables[1]
        ];

        var thrown = Assert.Throws<InvalidOperationException>(
            () => ProjectForm(contract));

        Assert.Equal("A modeled identifier was not an exact unique canonical key.", thrown.Message);
    }

    [Fact]
    public void BuildFields_WithWhitespaceVariableId_FailsClosed()
    {
        var contract = CreateContract();
        contract.Variables[0].VariableId = VariableId.From("  emailVar  ");

        var thrown = Assert.Throws<InvalidOperationException>(
            () => ProjectForm(contract));

        Assert.Equal("Form surface field references unknown variable 'emailVar'.", thrown.Message);
    }

    [Fact]
    public void BuildFields_WithNullField_SkipsField()
    {
        var contract = CreateContract();
        contract.Fields = [null!, contract.Fields[0], contract.Fields[1]];

        var fields = ProjectFields(contract);

        Assert.Equal(2, fields.Count);
    }

    [Fact]
    public void BuildFields_WithDuplicateFieldIds_FailsClosed()
    {
        var contract = CreateContract();
        contract.Fields =
        [
            CreateEditableField("email", "emailVar", "E-Mail 1"),
            CreateEditableField("email", "emailVar", "E-Mail 2"),
            contract.Fields[1]
        ];

        var thrown = Assert.Throws<InvalidOperationException>(
            () => ProjectForm(contract));

        Assert.Equal("A modeled identifier was not an exact unique canonical key.", thrown.Message);
    }

    [Fact]
    public void BuildFields_WithWhitespaceFieldId_FailsClosed()
    {
        var contract = CreateContract();
        contract.Fields[0].FieldId = FieldId.From("  email  ");

        var thrown = Assert.Throws<InvalidOperationException>(
            () => ProjectForm(contract));

        Assert.Equal("Form surface field 'email' was not found.", thrown.Message);
    }
}
