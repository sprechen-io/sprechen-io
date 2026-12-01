using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Speech.TestDoubles;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormDiscoveryTestFixture
{
    internal static FormContract CreateDiscoveryContract()
    {
        var stringFields = new GermanStringFieldFactory();
        var firstName = stringFields.Create(FieldId.From("firstNameField"), VariableId.From("firstName"), "Vorname");
        var street = stringFields.Create(FieldId.From("streetField"), VariableId.From("street"), "Straße");
        var houseNumber = stringFields.Create(FieldId.From("houseNumberField"), VariableId.From("houseNumber"), "Hausnummer");

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("form"),
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            EntryFieldGroupId = FieldGroupId.From("personal"),
            Variables = [firstName.Variable, street.Variable, houseNumber.Variable],
            Fields = [firstName.Field, street.Field, houseNumber.Field],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("personal"),
                    Title = new LocalizedText { ["de"] = "Persönliche Daten" },
                    Members =
                    [
                        GermanFormTestBuilder.CreateFieldMember("firstNameField"),
                        new FieldGroupMember { Kind = MemberKinds.FieldGroup, FieldGroupId = FieldGroupId.From("address") }
                    ]
                },
                GermanFormTestBuilder.CreateGroup("address", "Adresse", "streetField", "houseNumberField")
            ]
        };
    }
}
