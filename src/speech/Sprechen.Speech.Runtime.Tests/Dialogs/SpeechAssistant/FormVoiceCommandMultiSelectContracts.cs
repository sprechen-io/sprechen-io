using System.Text.Json;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Speech.TestDoubles;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandMultiSelectContracts
{
    private static readonly (string VariableId, string Label) ContactChannels = ("contactChannels", "Kontaktkanäle");

    internal static FormContract CreateOptionalNewsletterTopicsContract()
        => CreateContract("topics-form", 0, ("newsletterTopics", "Interessen"));

    internal static FormContract CreateRequiredContactChannelsContract()
        => CreateContract("channels-form", 1, ContactChannels);

    // Zwei Pflichtauswahlfelder machen nach dem ersten Abschluss die Übernahmerückmeldung beobachtbar; ein einzelnes Feld würde direkt zum Abschlussangebot führen.
    internal static FormContract CreateRequiredContactChannelsWithSecondFieldContract()
        => CreateContract("channels-form", 1, ContactChannels, ("secondChannels", "Zweitkanäle"));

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
            Fields = fields.Select(field => GermanFormTestBuilder.CreateField(
                field.VariableId, field.VariableId, field.Label)).ToList(),
            FieldGroups =
            [
                GermanFormTestBuilder.CreateGroup(
                    "main", "Präferenzen", fields.Select(field => field.VariableId).ToArray())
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
