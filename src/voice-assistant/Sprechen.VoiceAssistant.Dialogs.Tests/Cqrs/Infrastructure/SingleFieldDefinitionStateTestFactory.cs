using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.FormPrivacy;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Cqrs.Infrastructure;

internal static class SingleFieldDefinitionStateTestFactory
{
    internal static FormDialogDefinitionState Create(
        string fieldId,
        string fieldGroupId,
        VariableDefinition variable)
    {
        var fieldKey = FieldId.From(fieldId);
        var fieldGroupKey = FieldGroupId.From(fieldGroupId);
        var variablesById = ImmutableDictionary<VariableId, VariableDefinition>.Empty
            .Add(variable.VariableId, variable);
        var fieldsById = ImmutableDictionary<FieldId, FieldDefinition>.Empty
            .Add(fieldKey, new FieldDefinition
            {
                FieldId = fieldKey,
                VariableId = variable.VariableId
            });
        var fieldGroupsById = ImmutableDictionary<FieldGroupId, FieldGroupDefinition>.Empty
            .Add(fieldGroupKey, new FieldGroupDefinition { FieldGroupId = fieldGroupKey });

        return new FormDialogDefinitionState
        {
            Contract = new FormContract(),
            PolitenessLevel = PolitenessLevel.Formal,
            RequestedIsoCode = "de",
            LocalizationResolver = new FormLocalizationResolver(
                "de",
                new FormContract { DefaultLanguage = "de", SupportedLanguages = ["de"] },
                politenessLevel: PolitenessLevel.Formal,
                variablesById: variablesById,
                fieldGroupsById: fieldGroupsById),
            VariablesById = variablesById,
            FieldsById = fieldsById,
            FieldGroupsById = fieldGroupsById,
            OrderedFieldGroupIds = [fieldGroupId],
            FieldGroupIndexById = ImmutableDictionary<FieldGroupId, int>.Empty.Add(fieldGroupKey, 0),
            ParentFieldGroupById = ImmutableDictionary<FieldGroupId, string?>.Empty.Add(fieldGroupKey, null),
            OrderedFieldIds = [fieldId],
            FieldIndexById = ImmutableDictionary<FieldId, int>.Empty.Add(fieldKey, 0),
            FieldToFieldGroupId = ImmutableDictionary<FieldId, string>.Empty.Add(fieldKey, fieldGroupId),
            FieldToVariableId = ImmutableDictionary<FieldId, string>.Empty.Add(fieldKey, variable.VariableId.Value),
            EffectivePoliciesByVariableId = FormPrivacyTestFixture.ResolvePolicies(variablesById.Values),
            Constraints = []
        };
    }
}
