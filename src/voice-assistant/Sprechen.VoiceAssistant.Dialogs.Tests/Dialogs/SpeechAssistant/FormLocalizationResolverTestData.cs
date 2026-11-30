using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormLocalizationResolverTestData
{
    private const string DefaultLanguage = "de";
    private static readonly ImmutableArray<string> SupportedLanguages = ["de", "en", "fr"];

    internal static FormLocalizationResolver CreateResolver(
        string requestedIsoCode,
        IReadOnlyDictionary<string, VariableDefinition>? variables = null,
        IReadOnlyDictionary<string, FieldGroupDefinition>? fieldGroups = null,
        bool strictLocalization = false)
    {
        return new FormLocalizationResolver(
            requestedIsoCode,
            new FormContract
            {
                DefaultLanguage = DefaultLanguage,
                SupportedLanguages = [.. SupportedLanguages],
                StrictLocalization = strictLocalization
            },
            Sprechen.Mda.Contracts.V1.Catalog.PolitenessLevel.Formal,
            (variables ?? CreateVariables()).ToImmutableDictionary(kvp => VariableId.From(kvp.Key), kvp => kvp.Value),
            (fieldGroups ?? CreateFieldGroups()).ToImmutableDictionary(kvp => FieldGroupId.From(kvp.Key), kvp => kvp.Value));
    }

    internal static IReadOnlyDictionary<string, VariableDefinition> CreateVariables(
        params (string variableId, VariableDefinition variable)[] entries)
    {
        var dict = new Dictionary<string, VariableDefinition>(StringComparer.Ordinal);
        foreach (var (variableId, variable) in entries)
        {
            dict[variableId] = variable;
        }
        return dict;
    }

    internal static IReadOnlyDictionary<string, FieldGroupDefinition> CreateFieldGroups(
        params (string fieldGroupId, FieldGroupDefinition fieldGroup)[] entries)
    {
        var dict = new Dictionary<string, FieldGroupDefinition>(StringComparer.Ordinal);
        foreach (var (fieldGroupId, fieldGroup) in entries)
        {
            dict[fieldGroupId] = fieldGroup;
        }
        return dict;
    }
}
