using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandNavigationTestData
{
    internal static FormsCatalog CreateSharedVariablesCatalog()
    {
        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            GeneratedAt = "2026-01-01T00:00:00Z",
            Applications =
            [
                new ApplicationDescriptor
                {
                    ApplicationId = "sample.multi",
                    DisplayName = new LocalizedText { ["de"] = "Multi" },
                    Description = new LocalizedText { ["de"] = "Multi" },
                    SupportedLanguages = ["de"],
                    DefaultLanguage = "de",
                    Forms =
                    [
                        new FormDescriptor
                        {
                            FormId = FormId.From("part1"),
                            DisplayName = new LocalizedText { ["de"] = "Teil 1" },
                            Description = new LocalizedText { ["de"] = "Teil 1" },
                            LatestContractVersion = "1",
                            AvailableContractVersions = ["1"]
                        },
                        new FormDescriptor
                        {
                            FormId = FormId.From("part2"),
                            DisplayName = new LocalizedText { ["de"] = "Teil 2" },
                            Description = new LocalizedText { ["de"] = "Teil 2" },
                            LatestContractVersion = "1",
                            AvailableContractVersions = ["1"],
                            PrerequisiteForms = ["part1"],
                            SharedVariables = ["email"]
                        }
                    ]
                }
            ]
        };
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
