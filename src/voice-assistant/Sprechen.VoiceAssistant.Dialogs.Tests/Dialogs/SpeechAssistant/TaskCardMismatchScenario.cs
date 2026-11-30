using System.Collections.Immutable;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class TaskCardMismatchScenario
{
    internal static string Assess(
        string actual,
        TaskCardMetricCriteria metrics,
        bool choice = false,
        bool answerRelevant = true,
        bool set = false,
        bool booleanField = false)
    {
        var contract = CreateCardContract(choice, set, booleanField);
        var values = ImmutableDictionary<string, string>.Empty.Add("answer", actual);
        var relevant = answerRelevant
            ? new HashSet<string>(StringComparer.Ordinal) { "instruction-field", "answer-field" }
            : new HashSet<string>(StringComparer.Ordinal) { "instruction-field" };
        return TaskCardMismatchAssessor.Assess(
            contract,
            values,
            relevant,
            metrics.ProcessSubmitted,
            metrics.RequiredTotal,
            metrics.RequiredCompleted,
            metrics.ValidationErrors,
            metrics.TerminationClassification);
    }

    private static FormContract CreateCardContract(bool choice, bool set = false, bool booleanField = false)
    {
        var target = booleanField
            ? JsonDocument.Parse("\"ja, die Siegerehrung findet statt\"").RootElement
            : set
                ? JsonDocument.Parse("\"Musik, Weltraum, Geschichte\"").RootElement
                : JsonDocument.Parse("\"Wander-Pokal\"").RootElement;
        var valueType = booleanField
            ? JsonDocument.Parse("""{"kind":"boolean"}""").RootElement
            : set
                ? JsonDocument.Parse("""{"kind":"set","values":[{"code":"musik","displayName":{"de":"Musik"}},{"code":"weltraum","displayName":{"de":"Weltraum"}},{"code":"geschichte","displayName":{"de":"Geschichte"}}]}""").RootElement
            : choice
                ? JsonDocument.Parse("""{"kind":"string","values":[{"code":"red"},{"code":"blue"}]}""").RootElement
                : JsonDocument.Parse("""{"kind":"string"}""").RootElement;
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("form"),
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            EntryFieldGroupId = FieldGroupId.From("card"),
            Variables =
            [
                new VariableDefinition
                {
                    VariableId = VariableId.From("instruction"),
                    Name = "instruction",
                    ValueType = JsonDocument.Parse("""{"kind":"string"}""").RootElement,
                    InitialValue = target
                },
                new VariableDefinition
                {
                    VariableId = VariableId.From("answer"),
                    Name = "answer",
                    ValueType = valueType
                }
            ],
            Fields =
            [
                new FieldDefinition
                {
                    FieldId = FieldId.From("instruction-field"),
                    VariableId = VariableId.From("instruction"),
                    Editability = FieldEditability.ReadOnly
                },
                new FieldDefinition
                {
                    FieldId = FieldId.From("answer-field"),
                    VariableId = VariableId.From("answer"),
                    Editability = FieldEditability.UserEditable
                }
            ],
            FieldGroups =
            [
                new FieldGroupDefinition
                {
                    FieldGroupId = FieldGroupId.From("card"),
                    Members =
                    [
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("instruction-field") },
                        new FieldGroupMember { Kind = "field", FieldId = FieldId.From("answer-field") }
                    ]
                }
            ]
        };
    }
}

internal readonly record struct TaskCardMetricCriteria(
    bool ProcessSubmitted,
    int RequiredCompleted,
    int RequiredTotal,
    int ValidationErrors,
    string TerminationClassification);
