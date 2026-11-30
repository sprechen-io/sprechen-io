using System.Collections.Immutable;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormReadOnlyFieldNavigationFixture
{
    internal const string InstructionText = "Die Referenznummer steht oben rechts auf der Rechnung.";
    internal const string SensitiveText = "Interner Vorgang 12345678";
    internal const string RestrictedReadbackExample = "streng-geheimer-inhalt";

    private static readonly JsonElement StringValueType = JsonSerializer.SerializeToElement(new { kind = "string" });

    internal static FormInterpreterRuntimeOwner CreateInterpreter(FormContract contract)
        => new(
            contract,
            requestedIsoCode: "de",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));

    internal static FormContract CreateInstructionContract()
    {
        var reference = CreateReferenceField();
        var instruction = CreateInstructionField();
        var city = CreateStringField("city", "cityField", "Stadt", FieldEditability.UserEditable);

        return CreateMainForm(
            [reference, instruction, city],
            CreateGroup("main", "Hauptteil", reference.Field, instruction.Field, city.Field));
    }

    internal static FormContract CreateReadOnlyGroupContract(bool includeValuedInstruction = true)
    {
        var reference = CreateReferenceField();
        var emptyInstruction = CreateStringField(
            "emptyInstruction", "emptyInstructionField", "Leerhinweis", FieldEditability.ReadOnly);
        var mainGroup = CreateGroup("main", "Hauptteil", reference.Field);
        // Die Hinweisgruppe muss vom Einstieg aus über ein verschachteltes Gruppenmitglied erreichbar sein.
        mainGroup.Members.Add(new FieldGroupMember { Kind = "fieldGroup", FieldGroupId = FieldGroupId.From("info") });

        if (!includeValuedInstruction)
        {
            return CreateMainForm(
                [reference, emptyInstruction],
                mainGroup,
                CreateGroup("info", "Hinweise", emptyInstruction.Field));
        }

        var instruction = CreateInstructionField();
        return CreateMainForm(
            [reference, instruction, emptyInstruction],
            mainGroup,
            CreateGroup("info", "Hinweise", instruction.Field, emptyInstruction.Field));
    }

    internal static FormContract CreateRequiredReadOnlyContract(bool seedInstructionValue)
    {
        var contract = CreateInstructionContract();
        if (!seedInstructionValue)
        {
            // Ohne Anfangswert bleibt das schreibgeschützte Pflichtfeld leer
            // und kann durch Benutzereingabe nicht vervollständigt werden.
            contract.Variables.Single(variable => variable.VariableId.Value == "instruction").InitialValue = null;
        }

        contract.Constraints =
        [
            CreateRequiredConstraint("refRequired", "refField"),
            CreateRequiredConstraint("instructionRequired", "instructionField")
        ];

        return contract;
    }

    internal static FormContract CreatePrivacyClassedReadOnlyContract()
    {
        var reference = CreateReferenceField();
        var sensitive = CreateStringField("sensitiveNote", "sensitiveField", "Vertraulich", FieldEditability.ReadOnly);
        sensitive.Variable.PrivacyClass = PrivacyClass.Sensitive;
        sensitive.Variable.InitialValue = JsonSerializer.SerializeToElement(SensitiveText);

        var secret = CreateStringField("secretNote", "secretField", "Geheim", FieldEditability.ReadOnly);
        secret.Variable.PrivacyClass = PrivacyClass.Secret;
        secret.Variable.InitialValue = JsonSerializer.SerializeToElement(RestrictedReadbackExample);

        return CreateMainForm(
            [reference, sensitive, secret],
            CreateGroup("main", "Hauptteil", reference.Field, sensitive.Field, secret.Field));
    }

    private static (VariableDefinition Variable, FieldDefinition Field) CreateReferenceField()
        => CreateStringField("ref", "refField", "Referenznummer", FieldEditability.UserEditable);

    private static (VariableDefinition Variable, FieldDefinition Field) CreateInstructionField()
    {
        var instruction = CreateStringField("instruction", "instructionField", "Hinweis", FieldEditability.ReadOnly);
        instruction.Variable.InitialValue = JsonSerializer.SerializeToElement(InstructionText);
        return instruction;
    }

    private static (VariableDefinition Variable, FieldDefinition Field) CreateStringField(
        string variableId,
        string fieldId,
        string label,
        FieldEditability editability)
        => (
            new VariableDefinition
            {
                VariableId = VariableId.From(variableId),
                Name = variableId,
                ValueType = StringValueType
            },
            new FieldDefinition
            {
                FieldId = FieldId.From(fieldId),
                VariableId = VariableId.From(variableId),
                Label = new LocalizedText { ["de"] = label },
                Editability = editability
            });

    private static FieldGroupDefinition CreateGroup(string groupId, string title, params FieldDefinition[] fields)
        => new()
        {
            FieldGroupId = FieldGroupId.From(groupId),
            Title = new LocalizedText { ["de"] = title },
            Members = fields.Select(field => new FieldGroupMember { Kind = "field", FieldId = field.FieldId }).ToList()
        };

    private static FormContract CreateMainForm(
        (VariableDefinition Variable, FieldDefinition Field)[] entries,
        params FieldGroupDefinition[] groups)
        => new()
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("form"),
            DisplayName = new LocalizedText { ["de"] = "Formular" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            EntryFieldGroupId = FieldGroupId.From("main"),
            Variables = entries.Select(entry => entry.Variable).ToList(),
            Fields = entries.Select(entry => entry.Field).ToList(),
            FieldGroups = [.. groups]
        };

    private static ConstraintDefinition CreateRequiredConstraint(string constraintId, string fieldId)
        => new()
        {
            ConstraintId = constraintId,
            Target = new ConstraintTargetRef { Kind = "field", FieldId = FieldId.From(fieldId) },
            Severity = ConstraintSeverity.Error,
            Code = "form.required",
            Message = new LocalizedText { ["de"] = "Dieses Feld ist erforderlich." },
            Kind = ConstraintKind.Required
        };
}
