using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormContractPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

[Collection(FormContractPreflightGraphAndValueCollection.Name)]
public sealed class FormContractPreflightFieldGroupGraphTests
{
    [Fact]
    public void Validate_WhenFieldGroupsFormCycle_ReturnsFieldGroupCycleError()
    {
        var contract = CreateNameContract();
        contract.StrictLocalization = true;
        contract.EntryFieldGroupId = FieldGroupId.From("groupA");
        contract.FieldGroups =
        [
            new FieldGroupDefinition
            {
                FieldGroupId = FieldGroupId.From("groupA"),
                Title = new LocalizedText { ["de"] = "Gruppe A" },
                Members =
                [
                    new FieldGroupMember { Kind = "field", FieldId = FieldId.From("nameField") },
                    new FieldGroupMember { Kind = "fieldGroup", FieldGroupId = FieldGroupId.From("groupB") }
                ]
            },
            new FieldGroupDefinition
            {
                FieldGroupId = FieldGroupId.From("groupB"),
                Title = new LocalizedText { ["de"] = "Gruppe B" },
                Members =
                [
                    new FieldGroupMember { Kind = "fieldGroup", FieldGroupId = FieldGroupId.From("groupA") }
                ]
            }
        ];

        var result = FormContractPreflight.Validate(contract);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, e => e.Code == PreflightCodes.ErrorFieldGroupCycle);
    }

    [Fact]
    public void Validate_WhenFieldGroupNotReachableFromEntry_ReturnsFieldGroupUnreachableError()
    {
        var contract = CreateNameContract();
        contract.StrictLocalization = true;
        contract.FieldGroups.Add(new FieldGroupDefinition
        {
            FieldGroupId = FieldGroupId.From("orphan"),
            Title = new LocalizedText { ["de"] = "Orphan" },
            Members = []
        });

        var result = FormContractPreflight.Validate(contract);

        Assert.False(result.Ok);
        Assert.Contains(result.Errors, e =>
            e.Code == PreflightCodes.ErrorFieldGroupUnreachable
            && e.Id == "orphan");
    }
}
