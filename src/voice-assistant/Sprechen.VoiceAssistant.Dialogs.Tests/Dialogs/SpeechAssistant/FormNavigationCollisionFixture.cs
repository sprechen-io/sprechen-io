using Sprechen.Mda.Contracts.V1;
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
        var fixture = new FormJumpTargetResolverFixture(
            entryFields:
            [
                Field("streetField", "street", "Kontakt"),
                Field("mailField", "mail", "E-Mail", spokenName: "Kontakt")
            ],
            addressField: Field("cityField", "city", "Adresse"));

        var fieldNameSynonyms = new Dictionary<string, SynonymSet>(StringComparer.Ordinal)
        {
            ["mailField"] = new()
            {
                PrimaryName = new LocalizedText { ["de"] = "mail" },
                Synonyms = [new LocalizedText { ["de"] = "einstieg" }]
            }
        };

        return fixture.CreateResolver(fieldNameSynonyms);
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
