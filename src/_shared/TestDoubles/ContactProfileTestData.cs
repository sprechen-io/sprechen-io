using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.Tests.TestDoubles;

internal static class ContactProfileTestData
{
    internal static FormContract CreateContract(string applicationId)
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = applicationId,
            FormId = FormId.From("contact-demo"),
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            EntryFieldGroupId = FieldGroupId.From("entry"),
            StrictLocalization = false,
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("emailVar"),
                    Name = "email",
                    ValueType = ParseJsonElement("""{"kind":"string","formatHint":"email"}"""),
                    SemanticTag = "contact.email"
                },
                new VariableDefinition
                {
                    VariableId = VariableId.From("newsletterVar"),
                    Name = "newsletter",
                    ValueType = ParseJsonElement("""{"kind":"boolean"}""")
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("email"),
                    VariableId = VariableId.From("emailVar"),
                    Label = new LocalizedText { ["de"] = "E-Mail" },
                    HelpText = new LocalizedText { ["de"] = "Bitte geben Sie Ihre E-Mail-Adresse ein." },
                    Editability = FieldEditability.UserEditable
                },
                new FieldDefinition
                {
                    FieldId = FieldId.From("newsletter"),
                    VariableId = VariableId.From("newsletterVar"),
                    Label = new LocalizedText { ["de"] = "Newsletter" },
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("entry"),
                    Title = new LocalizedText { ["de"] = "Kontakt" },
                    Members =
                    [
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("email") },
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("newsletter") }
                    ]
                }
            ],
            Constraints = [CreateRequiredEmailConstraint()]
        };
    }

    internal static ConstraintDefinition CreateRequiredEmailConstraint() => new()
    {
        ConstraintId = "required-email",
        Target = new ConstraintTargetRef { Kind = "field", FieldId = FieldId.From("email") },
        Severity = ConstraintSeverity.Error,
        Code = "E_REQUIRED",
        Message = new LocalizedText { ["de"] = "E-Mail ist erforderlich." },
        Kind = ConstraintKind.Required
    };

    private static JsonElement ParseJsonElement(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
