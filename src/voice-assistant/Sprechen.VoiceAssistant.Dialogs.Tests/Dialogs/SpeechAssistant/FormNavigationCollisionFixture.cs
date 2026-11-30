using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormNavigationCollisionFixture
{
    // Jede Äußerung trifft zwei Stufen zugleich: „kontakt“ ist Bezeichnung des ersten und
    // gesprochener Name des zweiten Felds, „adresse“ Bezeichnung eines Felds und Titel seiner
    // Feldgruppe, „einstieg“ Titel einer Feldgruppe und Synonym eines Felds.
    public static FormJumpTargetResolver CreateResolver()
    {
        var orderedFieldIds = ImmutableArray.Create("streetField", "mailField", "cityField");
        var fieldsById = new Dictionary<string, FieldDefinition>(StringComparer.Ordinal)
        {
            ["streetField"] = Field("streetField", "street", "Kontakt"),
            ["mailField"] = Field("mailField", "mail", "E-Mail", spokenName: "Kontakt"),
            ["cityField"] = Field("cityField", "city", "Adresse")
        }.ToImmutableDictionary(kvp => FieldId.From(kvp.Key), kvp => kvp.Value);

        var fieldGroupsById = new Dictionary<string, FieldGroupDefinition>(StringComparer.Ordinal)
        {
            ["entry"] = new()
            {
                FieldGroupId = FieldGroupId.From("entry"),
                Title = new LocalizedText { ["de"] = "Einstieg" },
                Members =
                [
                    new FieldGroupMember { Kind = MemberKinds.Field, FieldId = FieldId.From("streetField") },
                    new FieldGroupMember { Kind = MemberKinds.Field, FieldId = FieldId.From("mailField") },
                    new FieldGroupMember { Kind = MemberKinds.FieldGroup, FieldGroupId = FieldGroupId.From("address") }
                ]
            },
            ["address"] = new()
            {
                FieldGroupId = FieldGroupId.From("address"),
                Title = new LocalizedText { ["de"] = "Adresse" },
                Members = [new FieldGroupMember { Kind = MemberKinds.Field, FieldId = FieldId.From("cityField") }]
            }
        };

        var localizationResolver = new FormLocalizationResolver(
            requestedIsoCode: "de",
            contract: new FormContract { DefaultLanguage = "de", SupportedLanguages = ["de"] },
            politenessLevel: PolitenessLevel.Formal,
            variablesById: ImmutableDictionary<VariableId, VariableDefinition>.Empty,
            fieldGroupsById: fieldGroupsById.ToImmutableDictionary(kvp => FieldGroupId.From(kvp.Key), kvp => kvp.Value));

        var navigatorState = new TestNavigatorState(
            orderedFieldIds,
            orderedFieldIds
                .Select((fieldId, index) => (fieldId, index))
                .ToImmutableDictionary(pair => pair.fieldId, pair => pair.index, StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["streetField"] = "entry",
                ["mailField"] = "entry",
                ["cityField"] = "address"
            }.ToImmutableDictionary(StringComparer.Ordinal),
            new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                ["entry"] = null,
                ["address"] = "entry"
            }.ToImmutableDictionary(StringComparer.Ordinal));

        var fieldNameSynonyms = new Dictionary<string, SynonymSet>(StringComparer.Ordinal)
        {
            ["mailField"] = new()
            {
                PrimaryName = new LocalizedText { ["de"] = "mail" },
                Synonyms = [new LocalizedText { ["de"] = "einstieg" }]
            }
        };

        return new FormJumpTargetResolver(
            orderedFieldIds,
            fieldsById,
            ImmutableArray.Create("entry", "address"),
            fieldNameSynonyms,
            localizationResolver,
            navigatorState);
    }

    private static FieldDefinition Field(string fieldId, string variableId, string label, string? spokenName = null)
        => new()
        {
            FieldId = FieldId.From(fieldId),
            VariableId = VariableId.From(variableId),
            Label = new LocalizedText { ["de"] = label },
            Editability = FieldEditability.UserEditable,
            Projections = spokenName is null
                ? null
                : new FieldProjections
                {
                    Voice = new FieldVoiceProjection { Names = new LocalizedText { ["de"] = spokenName } }
                }
        };
}
