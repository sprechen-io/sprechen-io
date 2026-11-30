using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormSurfaces;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormContractTestValues;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandSingleFieldContracts
{
    internal static FormContract CreateOneFieldContract()
        => CreateSingleFieldContract("one-field", "one-field", "Ein Feld", "Name", CreateStringVariable("name"));

    internal static FormContract CreateRequiredOneFieldContract()
        => CreateRequiredSingleStringFieldContract("one-field", "one-field", "Ein Feld", "name", "Name");

    internal static FormContract CreateInputModeContract(params string[] preferredInputModes)
        => CreateInputModeContractCore(formatHint: null, preferredInputModes);

    internal static FormContract CreateDigitFriendlyInputModeContract(params string[] preferredInputModes)
        => CreateInputModeContractCore(formatHint: "phone", preferredInputModes);

    internal static FormContract CreateRequiredSingleStringFieldContract(
        string applicationId,
        string formId,
        string displayName,
        string fieldId,
        string fieldLabel)
    {
        var contract = CreateSingleFieldContract(
            applicationId, formId, displayName, fieldLabel, CreateStringVariable(fieldId));
        contract.Constraints.Add(new ConstraintDefinition
        {
            ConstraintId = $"{fieldId}_required",
            Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = contract.Fields[0].FieldId },
            Severity = ConstraintSeverity.Error,
            Code = "form.required",
            Message = new LocalizedText { ["de"] = $"{fieldLabel} ist erforderlich." },
            Kind = ConstraintKind.Required
        });
        return contract;
    }

    private static FormContract CreateInputModeContractCore(string? formatHint, string[] preferredInputModes)
    {
        var contract = CreateSingleFieldContract(
            "one-field", "one-field", "Ein Feld", "Name", CreateStringVariable("name", formatHint));
        var field = contract.Fields[0];
        field.PreferredInputModes = preferredInputModes.ToList();
        field.Editability = FieldEditability.UserEditable;
        return contract;
    }

    private static FormContract CreateSingleFieldContract(
        string applicationId,
        string formId,
        string displayName,
        string fieldLabel,
        VariableDefinition variable)
    {
        var groupId = FieldGroupId.From("main");
        var fieldId = FieldId.From(variable.VariableId.Value);
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = applicationId,
            FormId = FormId.From(formId),
            DisplayName = new LocalizedText { ["de"] = displayName },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = groupId,
            StrictLocalization = true,
            Variables = [variable],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = fieldId,
                    VariableId = variable.VariableId,
                    Label = new LocalizedText { ["de"] = fieldLabel }
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = groupId,
                    Title = new LocalizedText { ["de"] = "Main" },
                    Members = [new FieldGroupMember { Kind = MemberKinds.Field, FieldId = fieldId }]
                }
            ]
        };
    }
}
