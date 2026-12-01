using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormJumpTargetResolverTests
{
    [Fact]
    public void TryResolve_WhenSpokenNameDiffersFromLabel_ReturnsFieldTarget()
    {
        var resolver = CreateResolver();

        AssertResolvesTo(resolver, "briefkasten", FormJumpTargetKind.Field, "emailField");
    }

    [Fact]
    public void TryResolve_WhenFieldLabelMatches_ReturnsFieldTarget()
    {
        var resolver = CreateResolver();

        AssertResolvesTo(resolver, "E-Mail-Adresse", FormJumpTargetKind.Field, "emailField");
    }

    [Fact]
    public void TryResolve_WhenPrimaryNameMatches_ReturnsFieldTarget()
    {
        var resolver = CreateResolver();

        AssertResolvesTo(resolver, "email", FormJumpTargetKind.Field, "emailField");
    }

    [Fact]
    public void TryResolve_WhenSynonymMatches_ReturnsFieldTarget()
    {
        var resolver = CreateResolver();

        AssertResolvesTo(resolver, "ort", FormJumpTargetKind.Field, "cityField");
    }

    [Fact]
    public void TryResolve_WhenSynonymMatchesMultipleVisibleFields_ReturnsFirstFieldInDocumentOrder()
    {
        var resolver = CreateResolver();

        AssertResolvesTo(resolver, "kontakt", FormJumpTargetKind.Field, "emailField");
    }

    [Fact]
    public void TryResolve_WhenSynonymMatchesUnavailableField_SkipsToVisibleCandidate()
    {
        var resolver = CreateResolver(availableFieldIds: ["cityField"]);

        AssertResolvesTo(resolver, "kontakt", FormJumpTargetKind.Field, "cityField");
    }

    [Fact]
    public void TryResolve_WhenOnlyUnavailableSynonymMatches_ReturnsFalse()
    {
        var resolver = CreateResolver(availableFieldIds: ["emailField"]);

        var resolved = resolver.TryResolve(FormJumpTarget.From("ort"), out var target);

        Assert.False(resolved);
        Assert.Null(target);
    }

    [Fact]
    public void TryResolve_WhenAudiblyOnlyFieldLabelMatches_ReturnsFieldTarget()
    {
        // Die Zielauflösung berücksichtigt hörbar verfügbare Felder. Der Testzustand bildet
        // ein solches Feld ohne Eingabeverfügbarkeit ab.
        var resolver = CreateResolver(audiblyOnlyFieldIds: ["cityField"]);

        AssertResolvesTo(resolver, "Stadt", FormJumpTargetKind.Field, "cityField");
    }

    [Fact]
    public void TryResolve_WhenGroupContainsOnlyAudiblyAvailableFields_ReturnsFieldGroupTarget()
    {
        // Auch eine Gruppe mit ausschließlich hörbar verfügbaren Feldern bleibt
        // ein auflösbares Sprungziel.
        var resolver = CreateResolver(audiblyOnlyFieldIds: ["cityField"]);

        AssertResolvesTo(resolver, "Adresse", FormJumpTargetKind.FieldGroup, "address");
    }

    [Fact]
    public void TryResolve_WhenFieldGroupTitleMatchesNavigableGroup_ReturnsFieldGroupTarget()
    {
        var resolver = CreateResolver();

        AssertResolvesTo(resolver, "Adresse", FormJumpTargetKind.FieldGroup, "address");
    }

    private static void AssertResolvesTo(
        FormJumpTargetResolver resolver,
        string spokenTarget,
        FormJumpTargetKind expectedKind,
        string expectedId)
    {
        var resolved = resolver.TryResolve(FormJumpTarget.From(spokenTarget), out var target);

        Assert.True(resolved);
        Assert.NotNull(target);
        Assert.Equal(expectedKind, target.Kind);
        Assert.Equal(expectedId, target.TargetId);
    }

    private static FormJumpTargetResolver CreateResolver(
        IReadOnlyCollection<string>? availableFieldIds = null,
        IReadOnlyCollection<string>? audiblyOnlyFieldIds = null)
    {
        var email = new FieldDefinition
        {
            FieldId = FieldId.From("emailField"),
            VariableId = VariableId.From("email"),
            Label = new LocalizedText { ["de"] = "E-Mail-Adresse" },
            Editability = FieldEditability.UserEditable,
            Projections = new FieldProjections
            {
                Voice = new FieldVoiceProjection
                {
                    Names = new LocalizedText { ["de"] = "briefkasten" }
                }
            }
        };
        var city = GermanFormTestBuilder.CreateField("cityField", "city", "Stadt", FieldEditability.UserEditable);
        var fixture = new FormJumpTargetResolverFixture(entryFields: [email], addressField: city);

        if (availableFieldIds is not null)
        {
            foreach (var fieldId in fixture.NavigatorState.OrderedFieldIds)
            {
                fixture.NavigatorState.SetFieldAvailable(fieldId, availableFieldIds.Contains(fieldId));
            }
        }

        if (audiblyOnlyFieldIds is not null)
        {
            foreach (var fieldId in audiblyOnlyFieldIds)
            {
                fixture.NavigatorState.SetFieldAudiblyOnly(fieldId);
            }
        }

        var fieldNameSynonyms = new Dictionary<string, SynonymSet>(StringComparer.Ordinal)
        {
            ["emailField"] = new()
            {
                PrimaryName = new LocalizedText { ["de"] = "email" },
                Synonyms =
                [
                    new LocalizedText { ["de"] = "kontakt" },
                    new LocalizedText { ["en"] = "mail" }
                ]
            },
            ["cityField"] = new()
            {
                PrimaryName = new LocalizedText { ["de"] = "stadt" },
                Synonyms =
                [
                    new LocalizedText { ["de"] = "ort" },
                    new LocalizedText { ["de"] = "kontakt" }
                ]
            }
        };

        return fixture.CreateResolver(fieldNameSynonyms);
    }
}
