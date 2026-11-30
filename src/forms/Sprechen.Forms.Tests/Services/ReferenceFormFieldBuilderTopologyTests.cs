using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Xunit;
using static Sprechen.Forms.Tests.Services.ReferenceFormFieldBuilderTestData;

namespace Sprechen.Forms.Tests.Services;

[Collection(nameof(ReferenceFormFieldBuilderTests))]
public sealed class ReferenceFormFieldBuilderTopologyTests
{
    [Fact]
    public void BuildFields_WhenContractContainsFields_ReturnsOrderedFieldsWithInputTypes()
    {
        var contract = CreateContract();

        var formProjection = ProjectForm(contract);
        var fields = formProjection.Fields;

        Assert.Equal("entry", formProjection.EntryFieldGroupId);
        Assert.Contains("entry", formProjection.FieldGroupsById.Keys);

        Assert.Collection(fields,
            email =>
            {
                Assert.Equal("email", email.FieldId);
                Assert.Equal("entry", email.FieldGroupId);
                Assert.Equal("E-Mail", email.Label);
                Assert.Equal("string", email.ValueTypeKind);
                Assert.False(email.CodeStyle);
                Assert.Equal("email", email.InputType);
                Assert.True(email.Required);
                Assert.True(email.IsUserEditable);
                Assert.Equal("Bitte geben Sie Ihre E-Mail-Adresse ein.", email.HelpText);
                Assert.Null(email.Placeholder);
            },
            newsletter =>
            {
                Assert.Equal("newsletter", newsletter.FieldId);
                Assert.Equal("entry", newsletter.FieldGroupId);
                Assert.Equal("Newsletter", newsletter.Label);
                Assert.Equal("boolean", newsletter.ValueTypeKind);
                Assert.False(newsletter.CodeStyle);
                Assert.Equal("select", newsletter.InputType);
                Assert.False(newsletter.Required);
                Assert.True(newsletter.IsUserEditable);
                Assert.NotNull(newsletter.Options);
                Assert.Equal(2, newsletter.Options!.Count);
            });
    }

    [Fact]
    public void BuildFields_WithNullSection_SkipsSection()
    {
        var contract = CreateContract();
        contract.FieldGroups = [null!, contract.FieldGroups[0]];

        var fields = ProjectFields(contract);

        Assert.NotEmpty(fields);
    }

    [Fact]
    public void BuildFields_WithNestedFieldGroups_TraversesRecursively()
    {
        var contract = CreateContract();
        contract.FieldGroups =
        [
            new FieldGroupDefinition
            {
                FieldGroupId = FieldGroupId.From("entry"),
                Title = new LocalizedText { ["de"] = "Entry" },
                Members =
                [
                    new FieldGroupMember { Kind = "fieldGroup", FieldGroupId = FieldGroupId.From("nested") }
                ]
            },
            new FieldGroupDefinition
            {
                FieldGroupId = FieldGroupId.From("nested"),
                Title = new LocalizedText { ["de"] = "Nested" },
                Members =
                [
                    CreateFieldMember("email")
                ]
            }
        ];

        var fields = ProjectFields(contract);

        Assert.Single(fields);
        Assert.Equal("email", fields[0].FieldId);
    }

    [Fact]
    public void BuildFields_WithCircularSectionReference_HandlesGracefully()
    {
        var contract = CreateContract();
        contract.FieldGroups =
        [
            new FieldGroupDefinition
            {
                FieldGroupId = FieldGroupId.From("entry"),
                Title = new LocalizedText { ["de"] = "Entry" },
                Members =
                [
                    CreateFieldMember("email"),
                    new FieldGroupMember { Kind = "fieldGroup", FieldGroupId = FieldGroupId.From("entry") }
                ]
            }
        ];

        var fields = ProjectFields(contract);

        Assert.Single(fields);
    }

    [Fact]
    public void BuildFields_WithNullMember_SkipsMember()
    {
        var contract = CreateContract();
        contract.FieldGroups[0].Members = [null!, CreateFieldMember("email")];

        var fields = ProjectFields(contract);

        Assert.Single(fields);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BuildFields_WithEmptyMemberFieldId_ThrowsInvalidOperationException(string? fieldId)
    {
        var contract = CreateContract();
        contract.FieldGroups[0].Members = [new FieldGroupMember { Kind = "field", FieldId = string.IsNullOrWhiteSpace(fieldId) ? null : FieldId.From(fieldId) }];

        Assert.Throws<InvalidOperationException>(() => ProjectForm(contract));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BuildFields_WithEmptyMemberFieldGroupId_ThrowsInvalidOperationException(string? fieldGroupId)
    {
        var contract = CreateContract();
        contract.FieldGroups =
        [
            new FieldGroupDefinition
            {
                FieldGroupId = FieldGroupId.From("entry"),
                Members = [new FieldGroupMember { Kind = "fieldGroup", FieldGroupId = string.IsNullOrWhiteSpace(fieldGroupId) ? null : FieldGroupId.From(fieldGroupId) }]
            }
        ];

        Assert.Throws<InvalidOperationException>(() => ProjectForm(contract));
    }

    [Fact]
    public void BuildFields_WithNonExistentSection_ThrowsInvalidOperationException()
    {
        var contract = CreateContract();
        contract.FieldGroups[0].Members = [new FieldGroupMember { Kind = "fieldGroup", FieldGroupId = FieldGroupId.From("nonexistent") }];

        Assert.Throws<InvalidOperationException>(() => ProjectForm(contract));
    }

    [Fact]
    public void BuildFields_WithNonExistentField_ThrowsInvalidOperationException()
    {
        var contract = CreateContract();
        contract.FieldGroups[0].Members = [CreateFieldMember("nonexistent")];

        Assert.Throws<InvalidOperationException>(() => ProjectForm(contract));
    }
}
