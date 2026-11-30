using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.Infrastructure;

/// <summary>
/// Erzeugt <see cref="FormInterpreterRuntimeOwner"/> mit einem kleinen Formularvertrag
/// für die Tests der CQRS-Handler.
/// </summary>
internal static class FormDialogRuntimeTestFixture
{
    public static FormInterpreterRuntimeOwner CreateInterpreter(
        IReadOnlyDictionary<string, string>? initialValuesByVariableId = null)
    {
        return new FormInterpreterRuntimeOwner(
            CreateContract(),
            requestedIsoCode: "de",
            initialValuesByVariableId ?? ImmutableDictionary<string, string>.Empty);
    }

    public static FormContract CreateContract()
    {
        var stringFields = new GermanStringFieldFactory();
        var name = stringFields.Create(FieldId.From("nameField"), VariableId.From("name"), "Name");
        var city = stringFields.Create(FieldId.From("cityField"), VariableId.From("city"), "Stadt");

        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("form"),
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables = [name.Variable, city.Variable],
            Fields = [name.Field, city.Field],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Hauptbereich" },
                    Members =
                    [
                        new FieldGroupMember { Kind = MemberKinds.Field, FieldId = FieldId.From("nameField") },
                        new FieldGroupMember { Kind = MemberKinds.Field, FieldId = FieldId.From("cityField") }
                    ]
                }
            ]
        };
    }
}
