using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormJumpTargetResolverFixture
{
    private const string EntryGroupId = "entry";
    private const string AddressGroupId = "address";

    private readonly ImmutableArray<string> _orderedFieldIds;
    private readonly ImmutableDictionary<FieldId, FieldDefinition> _fieldsById;
    private readonly FormLocalizationResolver _localizationResolver;

    internal FormJumpTargetResolverFixture(ImmutableArray<FieldDefinition> entryFields, FieldDefinition addressField)
    {
        var fields = entryFields.Add(addressField);
        _orderedFieldIds = fields.Select(field => field.FieldId.Value).ToImmutableArray();
        _fieldsById = fields.ToImmutableDictionary(field => field.FieldId);

        var entryGroup = GermanFormTestBuilder.CreateGroup(
            EntryGroupId, "Einstieg", entryFields.Select(field => field.FieldId.Value).ToArray());
        var addressGroup = GermanFormTestBuilder.CreateGroup(AddressGroupId, "Adresse", addressField.FieldId);
        entryGroup.Members.Add(new FieldGroupMember
        {
            Kind = MemberKinds.FieldGroup,
            FieldGroupId = addressGroup.FieldGroupId
        });

        _localizationResolver = new FormLocalizationResolver(
            requestedIsoCode: "de",
            contract: new FormContract { DefaultLanguage = "de", SupportedLanguages = ["de"] },
            politenessLevel: PolitenessLevel.Formal,
            variablesById: ImmutableDictionary<VariableId, VariableDefinition>.Empty,
            fieldGroupsById: ImmutableDictionary<FieldGroupId, FieldGroupDefinition>.Empty
                .Add(entryGroup.FieldGroupId, entryGroup)
                .Add(addressGroup.FieldGroupId, addressGroup));

        NavigatorState = new TestNavigatorState(
            _orderedFieldIds,
            _orderedFieldIds
                .Select((fieldId, index) => (fieldId, index))
                .ToImmutableDictionary(pair => pair.fieldId, pair => pair.index, StringComparer.Ordinal),
            entryFields
                .ToImmutableDictionary(field => field.FieldId.Value, _ => EntryGroupId, StringComparer.Ordinal)
                .Add(addressField.FieldId, AddressGroupId),
            ImmutableDictionary.Create<string, string?>(StringComparer.Ordinal)
                .Add(EntryGroupId, null)
                .Add(AddressGroupId, EntryGroupId));
    }

    internal TestNavigatorState NavigatorState { get; }

    internal FormJumpTargetResolver CreateResolver(Dictionary<string, SynonymSet> fieldNameSynonyms) =>
        new(
            _orderedFieldIds,
            _fieldsById,
            [EntryGroupId, AddressGroupId],
            fieldNameSynonyms,
            _localizationResolver,
            NavigatorState);
}
