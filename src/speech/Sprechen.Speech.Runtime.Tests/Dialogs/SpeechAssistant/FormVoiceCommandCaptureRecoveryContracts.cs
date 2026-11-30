using System.Text.Json;
using Sprechen.Mda.Contracts.V1;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandCaptureRecoveryContracts
{
    internal static FormContract CreateTwoGroupEnumBoundaryContract()
    {
        return TwoGroupFormContractBuilder.Create(
            "boundary-form",
            "Grenzformular",
            firstGroup: ("contact", "Kontakt", "email", "E-Mail"),
            secondGroup: ("order", "Bestellung", "productCategory", "Produktkategorie"),
            createSecondFieldConstraint: static fieldId => new ConstraintDefinition
            {
                ConstraintId = "productCategoryOneOf",
                Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = fieldId },
                Severity = ConstraintSeverity.Error,
                Code = "form.oneOf.invalid",
                Message = new LocalizedText { ["de"] = "Diese Kategorie ist nicht zulässig." },
                Kind = ConstraintKind.OneOf,
                AdditionalProperties = new Dictionary<string, JsonElement>
                {
                    ["values"] = JsonSerializer.SerializeToElement<string[]>(["buch", "film"])
                }
            });
    }
}
