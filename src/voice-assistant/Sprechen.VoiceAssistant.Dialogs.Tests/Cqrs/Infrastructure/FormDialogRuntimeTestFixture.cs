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

        return GermanMainFormTestContract.Create(
            applicationId: "app",
            formId: FormId.From("form"),
            variables: [name.Variable, city.Variable],
            fields: [name.Field, city.Field],
            fieldGroups:
            [
                GermanFormTestBuilder.CreateGroup("main", "Hauptbereich", "nameField", "cityField")
            ]);
    }
}
