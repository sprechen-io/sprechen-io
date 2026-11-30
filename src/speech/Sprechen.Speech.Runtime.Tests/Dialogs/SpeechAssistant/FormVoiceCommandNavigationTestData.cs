using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogCatalogFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandNavigationTestData
{
    internal static FormsCatalog CreateSharedVariablesCatalog()
    {
        var target = CreateGermanForm("part2", "Teil 2");
        target.PrerequisiteForms = ["part1"];
        target.SharedVariables = ["email"];

        return CreateCatalogWithApplications(
            [CreateGermanApplication("sample.multi", "Multi", CreateGermanForm("part1", "Teil 1"), target)]);
    }

    internal static FormContract CreateSharedVariablesTargetContract()
        => FormVoiceCommandSingleFieldContracts.CreateRequiredSingleStringFieldContract(
            "sample.multi", "part2", "Teil 2", "email", "E-Mail");

    // Zwei aufeinanderfolgende Gruppen mit einem Pflichtfeld in der zweiten Gruppe machen den Erhalt über die Gruppengrenze prüfbar.
    internal static FormContract CreateDiscoveryDemoContract()
    {
        return TwoGroupFormContractBuilder.Create(
            "discovery-demo",
            "Discovery Demo",
            firstGroup: ("notes", "Notizen", "parkingNote", "Parkhinweis"),
            secondGroup: ("contact", "Kontakt", "email", "E-Mail"),
            createSecondFieldConstraint: static fieldId => new ConstraintDefinition
            {
                ConstraintId = "emailRequired",
                Target = new ConstraintTargetRef { Kind = TargetKinds.Field, FieldId = fieldId },
                Severity = ConstraintSeverity.Error,
                Code = "form.required",
                Kind = ConstraintKind.Required,
                Message = new LocalizedText { ["de"] = "Die E-Mail ist erforderlich." }
            });
    }
}
