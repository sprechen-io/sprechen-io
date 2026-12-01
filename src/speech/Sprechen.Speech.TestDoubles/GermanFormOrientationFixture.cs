using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.Speech.TestDoubles;

public static class GermanFormOrientationFixture
{
    private const string PersonalGroupId = "personal";
    private const string PersonalGroupTitle = "Persönliche Daten";
    private const string StreetFieldId = "street";
    private const string StreetFieldLabel = "Straße";

    public static ApplicationDescriptor CreateApplication()
        => new()
        {
            ApplicationId = "test-app",
            DefaultLanguage = "de",
            SupportedLanguages = ["de", "en"],
            Forms =
            [
                new FormDescriptor
                {
                    FormId = FormId.From("main"),
                    DisplayName = new LocalizedText { ["de"] = "Hauptformular", ["en"] = "Hauptformular" }
                }
            ]
        };

    public static FormContract CreateContract()
        => new()
        {
            SupportedLanguages = ["de", "en", "fr", "es", "it"],
            DefaultLanguage = "de"
        };

    public static FormDiscoverySnapshot CreateTwoGroupDiscovery()
        => new(
            CurrentFieldGroupId: PersonalGroupId,
            CurrentFieldGroupTitle: PersonalGroupTitle,
            FieldGroups:
            [
                new FormFieldGroupDiscoveryItem(PersonalGroupId, PersonalGroupTitle, 1, IsCurrent: true),
                new FormFieldGroupDiscoveryItem("address", "Adresse", 2, IsCurrent: false)
            ],
            CurrentFieldGroupFields:
            [
                new FormFieldDiscoveryItem(StreetFieldId, PersonalGroupId, StreetFieldLabel, 1, IsCurrent: true)
            ]);

    public static FormStatusSnapshot CreateEntryStatus(int allFilled, int allTotal, int groupFilled, int groupTotal)
        => new(
            Navigation: new FormStatusNavigationPosition(
                CurrentFormId: null,
                CurrentFormIndex: null,
                TotalForms: null,
                CurrentFieldGroupId: PersonalGroupId,
                CurrentFieldGroupIndex: 1,
                TotalFieldGroups: 2,
                CurrentFieldId: StreetFieldId),
            Progress: new FormStatusCompletionProgress(
                AllFields: new FormStatusProgressDimension(allFilled, allTotal),
                RequiredFieldsOnly: new FormStatusProgressDimension(0, 0),
                FieldGroupBased: new FormStatusProgressDimension(groupFilled, groupTotal)),
            CurrentFieldLabel: StreetFieldLabel,
            CurrentFieldIndex: 1,
            CurrentFieldGroupTitle: PersonalGroupTitle,
            OpenRequiredFieldCount: 0,
            ValidationErrorCount: 0);

    public static VoiceDialogSettings CreateVoiceSettings(
        ProgressCalculationBasis progressBasis = ProgressCalculationBasis.AllFields)
        => new()
        {
            PolitenessLevel = PolitenessLevel.Formal,
            ProgressCalculationBasis = progressBasis
        };
}
