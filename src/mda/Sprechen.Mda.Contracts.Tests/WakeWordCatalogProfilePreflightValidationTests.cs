using Sprechen.Mda.Contracts.V1.Preflight;
using Sprechen.Mda.Contracts.V1.VoiceInterfaces;
using Xunit;

namespace Sprechen.Mda.Contracts.Tests;

public sealed class WakeWordCatalogProfilePreflightValidationTests
{
    private const string CatalogId = "wake-words";

    [Fact]
    public void ValidateActivationEntries_WhenCommandAnchorLeadInNormalizesToNoTokens_ReturnsInvariantError()
    {
        var catalog = CreateCatalog(activationLeadIn: "   ");

        var errors = ValidateActivationEntries(catalog);

        AssertActivationInvariant(errors, "$.commandAnchorLeadIns[0].leadIn");
    }

    [Fact]
    public void ValidateActivationEntries_WhenWakeWordNameNormalizesToNoTokens_ReturnsInvariantError()
    {
        var catalog = CreateCatalog(wakeWordName: "   ");

        var errors = ValidateActivationEntries(catalog);

        AssertActivationInvariant(errors, "$.activationProfilesByLanguage[0].wakeWordName");
    }

    [Fact]
    public void ValidateActivationEntries_WhenCatalogIsSound_ReturnsNoError()
    {
        var catalog = CreateCatalog();
        catalog.CommandAnchorLeadIns.Add(
            new CommandAnchorLeadIn { LeadIn = "ok", Role = CommandAnchorLeadInRoles.RecognitionOnly });

        var errors = ValidateActivationEntries(catalog);

        Assert.Empty(errors);
    }

    private static WakeWordCatalog CreateCatalog(string activationLeadIn = "okay", string wakeWordName = "guide")
        => new()
        {
            CommandAnchorLeadIns =
            [
                new CommandAnchorLeadIn { LeadIn = activationLeadIn, Role = CommandAnchorLeadInRoles.Activation }
            ],
            ActivationProfilesByLanguage =
            [
                new WakeWordLanguageProfile { LanguageCode = "de", WakeWordName = wakeWordName }
            ]
        };

    private static List<PreflightIssue> ValidateActivationEntries(WakeWordCatalog catalog)
    {
        var errors = new List<PreflightIssue>();
        WakeWordCatalogProfilePreflightValidation.ValidateActivationEntries(
            errors,
            catalog,
            "$",
            CatalogId);

        return errors;
    }

    private static void AssertActivationInvariant(List<PreflightIssue> errors, string path)
    {
        Assert.Contains(
            errors,
            error => error.Code == PreflightCodes.ErrorLanguageInvariantBroken
                && error.Path == path
                && error.Id == CatalogId);
    }
}
