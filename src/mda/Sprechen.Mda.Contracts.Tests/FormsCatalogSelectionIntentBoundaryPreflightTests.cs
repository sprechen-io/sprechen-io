using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Sprechen.Mda.Contracts.V1.Preflight;
using Xunit;
using static Sprechen.Mda.Contracts.Tests.FormsCatalogPreflightAssertions;
using static Sprechen.Mda.Contracts.Tests.FormsCatalogPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

public sealed class FormsCatalogSelectionIntentBoundaryPreflightTests
{
    [Theory]
    [InlineData("application")]
    [InlineData("form")]
    public void Validate_WhenSelectionNameIsAdjacentToButNotAnIntent_ReturnsNoSelectionError(string entityKind)
    {
        var catalog = CreateIntentCollisionCatalog(
            entityKind,
            "de",
            PolitenessLevel.Formal,
            CatalogVoiceIntentId.Help,
            CatalogVoiceIntentMatchMode.Phrase);
        var displayName = string.Equals(entityKind, "application", StringComparison.Ordinal)
            ? catalog.Applications[0].DisplayName
            : catalog.Applications[0].Forms[0].DisplayName;
        displayName["de@formal"] = "xintent help de formal commandx";

        var result = FormsCatalogPreflight.Validate(catalog);

        AssertNoSelectionNameErrors(result);
    }

    [Theory]
    [InlineData(CatalogVoiceIntentId.ChangeLanguage, "sprache wechseln", "sprache wechselnx deutsch")]
    [InlineData(CatalogVoiceIntentId.Search, "suche", "suchex beispiel")]
    [InlineData(CatalogVoiceIntentId.Describe, "beschreibe", "beschreibex beispiel")]
    [InlineData(CatalogVoiceIntentId.OpenCandidate, "oeffne", "oeffnex beispiel")]
    [InlineData(CatalogVoiceIntentId.SelectByNumber, "nummer", "nummerx unbekannt")]
    public void Validate_WhenPrefixIsNotFollowedByPhraseBoundary_DoesNotReturnSelectionError(
        string intentId,
        string prefix,
        string displayName)
    {
        var catalog = CreateValidCatalog();
        catalog.Applications[0].DisplayName["de"] = displayName;
        catalog.SelectionDialog.Intents.Add(new CatalogVoiceIntent
        {
            IntentId = intentId,
            MatchMode = CatalogVoiceIntentMatchMode.Prefix,
            Utterances = [new LocalizedText { ["de"] = prefix }]
        });

        var result = FormsCatalogPreflight.Validate(catalog);

        AssertNoSelectionNameErrors(result);
    }

    private static FormsCatalog CreateIntentCollisionCatalog(
        string entityKind,
        string language,
        PolitenessLevel targetPoliteness,
        string intentId,
        string matchMode)
    {
        var formalUtterance = $"intent {intentId} {language} formal command";
        var informalUtterance = $"intent {intentId} {language} informal command";
        var formalName = BuildIntentCollisionName(formalUtterance, intentId, matchMode);
        var informalName = BuildIntentCollisionName(informalUtterance, intentId, matchMode);
        var targetName = targetPoliteness == PolitenessLevel.Formal ? formalName : informalName;
        var safeName = $"safe {entityKind} {language} {ToWireValue(targetPoliteness)}";

        var applicationDisplayName = CreateRegisterText(
            language,
            string.Equals(entityKind, "application", StringComparison.Ordinal) && targetPoliteness == PolitenessLevel.Formal ? targetName : safeName,
            string.Equals(entityKind, "application", StringComparison.Ordinal) && targetPoliteness == PolitenessLevel.Informal ? targetName : safeName);
        var formDisplayName = CreateRegisterText(
            language,
            string.Equals(entityKind, "form", StringComparison.Ordinal) && targetPoliteness == PolitenessLevel.Formal ? targetName : $"safe form formal {language}",
            string.Equals(entityKind, "form", StringComparison.Ordinal) && targetPoliteness == PolitenessLevel.Informal ? targetName : $"safe form informal {language}");

        var selectionDialog = new ApplicationSelectionDialog
        {
            SchemaVersion = "1",
            ModelVersion = "2",
            SelectionDialogId = "selection.intent-collision",
            SupportedLanguages = [language],
            DefaultLanguage = language,
            StrictLocalization = true
        };
        if (!string.Equals(intentId, CatalogVoiceIntentId.SelectByNumber, StringComparison.Ordinal))
        {
            selectionDialog.Intents.Add(new CatalogVoiceIntent
            {
                IntentId = intentId,
                MatchMode = matchMode,
                Utterances =
                [
                    CreateRegisterText(language, formalUtterance, informalUtterance)
                ]
            });
        }

        return new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            SelectionDialog = selectionDialog,
            Applications =
            [
                new ApplicationDescriptor
                {
                    ApplicationId = "collision-app",
                    DisplayName = applicationDisplayName,
                    Description = CreateRegisterText(language, "application description formal", "application description informal"),
                    SupportedLanguages = [language],
                    DefaultLanguage = language,
                    Forms =
                    [
                        new FormDescriptor
                        {
                            FormId = FormId.From("collision-form"),
                            DisplayName = formDisplayName,
                            Description = CreateRegisterText(language, "form description formal", "form description informal"),
                            LatestContractVersion = "1",
                            AvailableContractVersions = ["1"]
                        }
                    ]
                }
            ]
        };
    }

    private static string BuildIntentCollisionName(string utterance, string intentId, string matchMode)
    {
        if (string.Equals(intentId, CatalogVoiceIntentId.SelectByNumber, StringComparison.Ordinal))
        {
            return "1";
        }

        return string.Equals(matchMode, CatalogVoiceIntentMatchMode.Prefix, StringComparison.Ordinal)
            ? $"{utterance} target"
            : utterance;
    }

    private static LocalizedText CreateRegisterText(string language, string formal, string informal) => new()
    {
        [$"{language}@formal"] = formal,
        [$"{language}@informal"] = informal
    };

    private static string ToWireValue(PolitenessLevel politenessLevel)
    {
        return politenessLevel switch
        {
            PolitenessLevel.Formal => "formal",
            PolitenessLevel.Informal => "informal",
            _ => throw new ArgumentOutOfRangeException(nameof(politenessLevel), politenessLevel, "Unknown politeness level.")
        };
    }
}
