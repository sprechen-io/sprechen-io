using Sprechen.Contracts.FormSurfaces;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Xunit;

namespace Sprechen.Contracts.Tests.FormSurfaces.Projection;

public sealed class FormSurfaceProjectionIndexBuilderTests
{
    private readonly FormSurfaceProjectionTestContractFactory _factory = new();

    [Fact]
    public void FormSurfaceProjectionIndexBuilder_KeepsExactOrdinalKeysAndRejectsDuplicates()
    {
        var contract = _factory.CreateContractShell();
        contract.Variables =
        [
            _factory.CreateVariable("emailVar", """{"kind":"string"}"""),
            _factory.CreateVariable("EMAILVAR", """{"kind":"string"}""")
        ];
        contract.Fields = [_factory.CreateField("email", "emailVar", "E-Mail")];
        contract.FieldGroups =
        [
            new FieldGroupDefinition
            {
                FieldGroupId = FieldGroupId.From("entry"),
                Title = new LocalizedText { ["de"] = "Entry" },
                Members = []
            }
        ];

        var index = new FormSurfaceProjectionIndexBuilder().Build(contract);

        Assert.Equal(2, index.VariablesById.Count);
        Assert.True(index.VariablesById.ContainsKey("emailVar"));
        Assert.True(index.VariablesById.ContainsKey("EMAILVAR"));
        Assert.False(index.VariablesById.ContainsKey("EMAILVAR".ToLowerInvariant()));
        Assert.True(index.FieldsById.ContainsKey("email"));
        Assert.False(index.FieldsById.ContainsKey(" email "));
        Assert.True(index.FieldGroupsById.ContainsKey("entry"));

        contract.Variables.Add(_factory.CreateVariable("emailVar", """{"kind":"string"}"""));
        Assert.Throws<InvalidOperationException>(() => new FormSurfaceProjectionIndexBuilder().Build(contract));
    }
}
