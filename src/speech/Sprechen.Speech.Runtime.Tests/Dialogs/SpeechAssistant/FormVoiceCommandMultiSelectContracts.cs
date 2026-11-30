using System.Text.Json;
using Sprechen.Mda.Contracts.V1;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandMultiSelectContracts
{
    // Ein Auswahlfeld mit drei Optionen, ohne ausdrücklich gesetzte Höchstzahl und mit der angegebenen Mindestzahl.
    internal static FormContract CreateMultiSelectContract(
        string applicationId,
        string variableId,
        string fieldLabel,
        int minSelected)
        => CreateContract(applicationId, minSelected, (variableId, fieldLabel));

    // Zwei Pflichtauswahlfelder machen nach dem ersten Abschluss die Übernahmerückmeldung beobachtbar; ein einzelnes Feld würde direkt zum Abschlussangebot führen.
    internal static FormContract CreateTwoMultiSelectContract(
        string applicationId,
        string firstVariableId,
        string firstLabel,
        string secondVariableId,
        string secondLabel)
        => CreateContract(applicationId, 1, (firstVariableId, firstLabel), (secondVariableId, secondLabel));

    private static FormContract CreateContract(
        string applicationId,
        int minSelected,
        params (string VariableId, string Label)[] fields)
        => new()
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = applicationId,
            FormId = FormId.From(applicationId),
            DisplayName = new LocalizedText { ["de"] = "Mehrfachauswahl" },
            SupportedLanguages = ["de"],
            EntryFieldGroupId = FieldGroupId.From("main"),
            StrictLocalization = true,
            Variables = fields.Select(field => new VariableDefinition
            {
                VariableId = VariableId.From(field.VariableId),
                Name = field.VariableId,
                ValueType = CreateSetValueType(minSelected)
            }).ToList(),
            Fields = fields.Select(field => new FieldDefinition
            {
                FieldId = FieldId.From(field.VariableId),
                VariableId = VariableId.From(field.VariableId),
                Label = new LocalizedText { ["de"] = field.Label }
            }).ToList(),
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("main"),
                    Title = new LocalizedText { ["de"] = "Präferenzen" },
                    Members = fields.Select(field => new FieldGroupMember
                    {
                        Kind = "field",
                        FieldId = FieldId.From(field.VariableId)
                    }).ToList()
                }
            ]
        };

    private static JsonElement CreateSetValueType(int minSelected)
    {
        using var setValueType = JsonDocument.Parse(
            "{\"kind\":\"set\",\"values\":[" +
            "{\"code\":\"email\",\"displayName\":{\"de\":\"E-Mail\"}}," +
            "{\"code\":\"phone\",\"displayName\":{\"de\":\"Telefon\"}}," +
            "{\"code\":\"sms\",\"displayName\":{\"de\":\"SMS\"}}]," +
            $"\"minSelected\":{minSelected}}}");
        return setValueType.RootElement.Clone();
    }
}
