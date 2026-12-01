using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;
using static Sprechen.Forms.Tests.Services.ReferenceFormFieldBuilderTestData;

namespace Sprechen.Forms.Tests.Services;

[Collection(nameof(ReferenceFormFieldBuilderTests))]
public sealed class ReferenceFormFieldBuilderEditabilityTests
{
    [Fact]
    public void BuildFields_WithReadOnlyField_ProjectsReadOnlyDisplaySignal()
    {
        var contract = CreateContract();
        contract.Fields[0].Editability = FieldEditability.ReadOnly;

        var fields = ProjectFields(contract);

        Assert.Collection(fields,
            readOnlyField =>
            {
                Assert.False(readOnlyField.IsUserEditable);
                Assert.True(readOnlyField.IsReadOnlyDisplay);
            },
            editableField =>
            {
                Assert.True(editableField.IsUserEditable);
                Assert.False(editableField.IsReadOnlyDisplay);
            });
    }

    [Fact]
    public void BuildFields_WithComputedField_KeepsReadOnlyDisplayFalse()
    {
        var contract = CreateContract();
        contract.Fields[0].Editability = FieldEditability.Computed;

        var fields = ProjectFields(contract);

        Assert.False(fields[0].IsUserEditable);
        Assert.False(fields[0].IsReadOnlyDisplay);
    }
}
