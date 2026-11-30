using System.Collections.Immutable;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormDialogRuntimeContractFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection("Form dialog runtime owner")]
public sealed class FormDialogRuntimeOwnerValidationTests
{
    [Fact]
    public async Task ValidateAll_WhenRequiredMissing_ReturnsViolation()
    {
        var contract = CreateRequiredContract();
        var interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);

        var violations = await interpreter.ValidateAllAsync();

        var violation = Assert.Single(violations);
        Assert.Equal("nameRequired", violation.ConstraintId);
        Assert.Equal("nameField", violation.FieldId);

        var result = await interpreter.TryApplyTranscriptAsync("Max");
        Assert.True(result.ValueCaptured);
        Assert.Empty(result.Violations);

        Assert.Empty(await interpreter.ValidateAllAsync());
    }

    [Fact]
    public async Task ValidateAll_WhenEndDateBeforeStartDate_ReturnsCrossFieldDateViolation()
    {
        // Die feldübergreifende Datumsregel meldet ihren Fehlercode, wenn das Enddatum vor dem Beginn liegt.
        // Der Test setzt die Werte direkt im Interpreter und durchläuft keinen Browserdialog.
        var contract = CreateDateOrderContract();
        var initialValues = ImmutableDictionary<string, string>.Empty
            .Add("startDate", "2026-04-10")
            .Add("endDate", "2026-04-01");
        var interpreter = new FormInterpreterRuntimeOwner(contract, "de", initialValues);

        var violation = Assert.Single(await interpreter.ValidateAllAsync());
        Assert.Equal("endAfterStart", violation.ConstraintId);
        Assert.Equal("form.dateOrder", violation.Code);
        Assert.Equal("endDateField", violation.FieldId);
    }

    [Fact]
    public async Task ValidateAll_WhenEndDateAfterStartDate_ReturnsNoCrossFieldDateViolation()
    {
        var contract = CreateDateOrderContract();
        var initialValues = ImmutableDictionary<string, string>.Empty
            .Add("startDate", "2026-04-01")
            .Add("endDate", "2026-04-10");
        var interpreter = new FormInterpreterRuntimeOwner(contract, "de", initialValues);

        Assert.Empty(await interpreter.ValidateAllAsync());
    }

    [Fact]
    public async Task ValidateAll_WhenFormTargetedCrossFieldFails_EmitsExactlyOneViolation()
    {
        // Eine Regel für das gesamte Formular darf nur einen Verstoß liefern,
        // damit sie nicht für jedes sichtbare Feld erneut gezählt wird.
        var contract = CreateFormTargetedCrossFieldContract();
        var initialValues = ImmutableDictionary<string, string>.Empty
            .Add("startDate", "2026-04-10")
            .Add("endDate", "2026-04-01");
        var interpreter = new FormInterpreterRuntimeOwner(contract, "de", initialValues);

        var violation = Assert.Single(await interpreter.ValidateAllAsync());
        Assert.Equal("endAfterStart", violation.ConstraintId);
    }

    [Fact]
    public async Task GetStatusSnapshot_TracksCompletionAcrossFieldsAndFieldGroups()
    {
        var contract = CreateTwoSectionRequiredContract();
        var interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);

        var initial = (await interpreter.GetStatusSnapshotAsync());

        Assert.Equal(0, initial.Progress.AllFields.Completed);
        Assert.Equal(0, initial.Progress.RequiredFieldsOnly.Completed);
        Assert.Equal(0, initial.Progress.FieldGroupBased.Completed);
        Assert.Equal(2, initial.OpenRequiredFieldCount);
        Assert.Equal(2, initial.ValidationErrorCount);

        var firstApply = await interpreter.TryApplyTranscriptAsync("Max");
        Assert.True(firstApply.ValueCaptured);
        Assert.True(await interpreter.TryMoveFocusNextAsync());

        var afterFirstField = (await interpreter.GetStatusSnapshotAsync());
        Assert.Equal(1, afterFirstField.Progress.AllFields.Completed);
        Assert.Equal(1, afterFirstField.Progress.RequiredFieldsOnly.Completed);
        Assert.Equal(1, afterFirstField.Progress.FieldGroupBased.Completed);
        Assert.Equal(1, afterFirstField.OpenRequiredFieldCount);
        Assert.Equal(1, afterFirstField.ValidationErrorCount);
        Assert.Equal(2, afterFirstField.Navigation.CurrentFieldGroupIndex);
        Assert.Equal(2, afterFirstField.Navigation.TotalFieldGroups);

        var secondApply = await interpreter.TryApplyTranscriptAsync("Berlin");
        Assert.True(secondApply.ValueCaptured);

        var completed = (await interpreter.GetStatusSnapshotAsync());
        Assert.Equal(2, completed.Progress.AllFields.Completed);
        Assert.Equal(2, completed.Progress.RequiredFieldsOnly.Completed);
        Assert.Equal(2, completed.Progress.FieldGroupBased.Completed);
        Assert.Equal(0, completed.OpenRequiredFieldCount);
        Assert.Equal(0, completed.ValidationErrorCount);
    }

    [Fact]
    public async Task GetStatusSnapshot_WhenCrossGroupConstraintFails_KeepsUnrelatedFieldGroupsComplete()
    {
        var contract = CreateTwoSectionCrossGroupContract();
        var interpreter = new FormInterpreterRuntimeOwner(contract, "de", ImmutableDictionary<string, string>.Empty);

        var firstApply = await interpreter.TryApplyTranscriptAsync("Max");
        Assert.True(firstApply.ValueCaptured);
        Assert.True(await interpreter.TryMoveFocusNextAsync());

        var secondApply = await interpreter.TryApplyTranscriptAsync("Berlin");
        Assert.True(secondApply.ValueCaptured);

        var status = (await interpreter.GetStatusSnapshotAsync());

        Assert.Equal(1, status.ValidationErrorCount);
        Assert.Equal(1, status.Progress.AllFields.Completed);
        Assert.Equal(1, status.Progress.RequiredFieldsOnly.Completed);
        Assert.Equal(1, status.Progress.FieldGroupBased.Completed);
        Assert.Equal(2, status.Navigation.TotalFieldGroups);
    }

    [Fact]
    public async Task GetStatusSnapshot_WhenOnlyNonRequiredErrorExists_DoesNotIncreaseOpenRequiredCount()
    {
        var contract = CreatePatternOnlyContract();
        var initialValues = ImmutableDictionary.Create<string, string>()
            .Add("postalCode", "abc");
        var interpreter = new FormInterpreterRuntimeOwner(contract, "de", initialValues);

        var status = (await interpreter.GetStatusSnapshotAsync());

        Assert.Equal(1, status.ValidationErrorCount);
        Assert.Equal(0, status.OpenRequiredFieldCount);
    }

    private static FormContract CreateDateOrderContract()
    {
        var dateValueType = JsonDocument.Parse("{\"kind\":\"date\"}").RootElement;
        var comparison = JsonDocument.Parse(
            "{\"leftVariableId\":\"endDate\",\"rightVariableId\":\"startDate\",\"operator\":\"gte\"}").RootElement;

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "test",
            FormId = FormId.From("date-order"),
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables =
            [
                new VariableDefinition { VariableId = VariableId.From("startDate"), Name = "startDate", ValueType = dateValueType },
                new VariableDefinition { VariableId = VariableId.From("endDate"), Name = "endDate", ValueType = dateValueType }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("startDateField"),
                    VariableId = VariableId.From("startDate"),
                    Label = new LocalizedText { ["de"] = "Startdatum" },
                    Editability = FieldEditability.UserEditable
                },
                new FieldDefinition
                {
                    FieldId = FieldId.From("endDateField"),
                    VariableId = VariableId.From("endDate"),
                    Label = new LocalizedText { ["de"] = "Enddatum" },
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Zeitraum" },
                    Members =
                    [
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("startDateField") },
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("endDateField") }
                    ]
                }
            ],
            Constraints =
            [
                new ConstraintDefinition
                {
                    ConstraintId = "endAfterStart",
                    Target = new ConstraintTargetRef { Kind = "field", FieldId = FieldId.From("endDateField") },
                    Severity = ConstraintSeverity.Error,
                    Code = "form.dateOrder",
                    Message = new LocalizedText { ["de"] = "Das Enddatum muss nach dem Startdatum liegen." },
                    Remediation = new LocalizedText { ["de"] = "Bitte ein Enddatum am oder nach dem Startdatum angeben." },
                    Kind = ConstraintKind.CompareVariables,
                    AdditionalProperties = new Dictionary<string, JsonElement>
                    {
                        ["leftVariableId"] = comparison.GetProperty("leftVariableId"),
                        ["rightVariableId"] = comparison.GetProperty("rightVariableId"),
                        ["operator"] = comparison.GetProperty("operator")
                    }
                }
            ]
        };
    }

    private static FormContract CreateFormTargetedCrossFieldContract()
    {
        var contract = CreateDateOrderContract();
        contract.FormId = FormId.From("form-targeted-cross-field");

        contract.Constraints[0].Target = new ConstraintTargetRef { Kind = "form" };
        return contract;
    }

    private static FormContract CreateTwoSectionRequiredContract()
    {
        var stringValueType = JsonDocument.Parse("{\"kind\":\"string\"}").RootElement;

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "test",
            FormId = FormId.From("status"),
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("personal"),
            StrictLocalization = true,
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("firstName"),
                    Name = "firstName",
                    ValueType = stringValueType
                },
                new VariableDefinition
                {
                    VariableId = VariableId.From("city"),
                    Name = "city",
                    ValueType = stringValueType
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("firstNameField"),
                    VariableId = VariableId.From("firstName"),
                    Label = new LocalizedText { ["de"] = "Vorname" },
                    Editability = FieldEditability.UserEditable
                },
                new FieldDefinition
                {
                    FieldId = FieldId.From("cityField"),
                    VariableId = VariableId.From("city"),
                    Label = new LocalizedText { ["de"] = "Stadt" },
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("personal"),
                    Title = new LocalizedText { ["de"] = "Persönlich" },
                    Members =
                    [
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("firstNameField") },
                        new FieldGroupMember { Kind = MemberKinds.FieldGroup, FieldGroupId = FieldGroupId.From("contact") }
                    ]
                },
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("contact"),
                    Title = new LocalizedText { ["de"] = "Kontakt" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("cityField") }]
                }
            ],
            Constraints =
            [
                CreateRequiredConstraint("firstNameRequired", "firstNameField", "Vorname ist erforderlich."),
                CreateRequiredConstraint("cityRequired", "cityField", "Stadt ist erforderlich.")
            ]
        };
    }

    private static FormContract CreateTwoSectionCrossGroupContract()
    {
        var contract = CreateTwoSectionRequiredContract();
        contract.Constraints.Add(new ConstraintDefinition
        {
            ConstraintId = "crossGroupGuard",
            Target = new ConstraintTargetRef { Kind = "field", FieldId = FieldId.From("firstNameField") },
            Scope = ConstraintScope.CrossGroup,
            Severity = ConstraintSeverity.Error,
            Code = "form.crossGroup.invalid",
            Message = new LocalizedText { ["de"] = "Ungueltige feldgruppenuebergreifende Kombination." },
            Kind = ConstraintKind.Pattern,
            AdditionalProperties = new Dictionary<string, JsonElement>
            {
                ["pattern"] = JsonDocument.Parse("\"^X$\"").RootElement
            }
        });

        return contract;
    }

    private static FormContract CreatePatternOnlyContract()
    {
        var stringValueType = JsonDocument.Parse("{\"kind\":\"string\"}").RootElement;

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "test",
            FormId = FormId.From("pattern-only"),
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("postalCode"),
                    Name = "postalCode",
                    ValueType = stringValueType
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("postalCodeField"),
                    VariableId = VariableId.From("postalCode"),
                    Label = new LocalizedText { ["de"] = "PLZ" },
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = [new FieldGroupMember { Kind = "field", FieldId = FieldId.From("postalCodeField") }]
                }
            ],
            Constraints =
            [
                new ConstraintDefinition
                {
                    ConstraintId = "postalCodePattern",
                    Target = new ConstraintTargetRef { Kind = "field", FieldId = FieldId.From("postalCodeField") },
                    Severity = ConstraintSeverity.Error,
                    Code = "form.pattern.invalid",
                    Message = new LocalizedText { ["de"] = "PLZ ungültig." },
                    Kind = ConstraintKind.Pattern,
                    AdditionalProperties = new Dictionary<string, JsonElement>
                    {
                        ["pattern"] = JsonDocument.Parse("\"^[0-9]{5}$\"").RootElement
                    }
                }
            ]
        };
    }
}
