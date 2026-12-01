using Sprechen.Mda.Contracts.V1.Fields;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;
using static Sprechen.Mda.Contracts.Tests.ReusableFieldDefinitionTestData;

namespace Sprechen.Mda.Contracts.Tests.FormContracts;

public sealed class FormContractFieldBindingResolverTests
{
    [Fact]
    public void Resolve_WhenReusableConstraintTargetsOwnFieldDefinition_RewritesConstraintTargetToLocalFieldId()
    {
        var bindings = new[] { CreateSharedEmailBinding() };
        var definitionsById = new Dictionary<string, ReusableFieldDefinition>(StringComparer.Ordinal)
        {
            ["sharedEmailField"] = CreateSharedEmailField()
        };

        var resolved = FormContractFieldBindingResolver.Resolve(bindings, definitionsById);

        var resolvedConstraint = Assert.Single(Assert.Single(resolved).FieldConstraints!);
        Assert.Equal("localEmailField", resolvedConstraint.Target.FieldId);
    }
}
