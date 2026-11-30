using Sprechen.Mda.Contracts.V1.Preflight;
using Sprechen.Mda.Contracts.V1.VoiceInterfaces;
using Xunit;

namespace Sprechen.Mda.Contracts.Tests;

public sealed class WakeWordCatalogProfilePreflightValidationTests
{
    [Fact]
    public void ValidateActivationEntries_WhenCommandAnchorLeadInNormalizesToNoTokens_ReturnsInvariantError()
    {
        var catalog = CreateCatalog(activationLeadIn: "   ", wakeWordName: "guide");

        var errors = ValidateActivationEntries(catalog);

        Assert.Contains(
            errors,
            error => error.Code == PreflightCodes.ErrorLanguageInvariantBroken
                && error.Path == "$.commandAnchorLeadIns[0].leadIn"
                && error.Id == "wake-words");
    }

    [Fact]
    public void ValidateActivationEntries_WhenWakeWordNameNormalizesToNoTokens_ReturnsInvariantError()
    {
        var catalog = CreateCatalog(activationLeadIn: "okay", wakeWordName: "   ");

        var errors = ValidateActivationEntries(catalog);

        Assert.Contains(
            errors,
            error => error.Code == PreflightCodes.ErrorLanguageInvariantBroken
                && error.Path == "$.activationProfilesByLanguage[0].wakeWordName"
                && error.Id == "wake-words");
    }

    [Fact]
    public void ValidateActivationEntries_WhenCatalogIsSound_ReturnsNoError()
    {
        var catalog = CreateCatalog(activationLeadIn: "okay", wakeWordName: "guide");
        catalog.CommandAnchorLeadIns.Add(
            new CommandAnchorLeadIn { LeadIn = "ok", Role = CommandAnchorLeadInRoles.RecognitionOnly });

        var errors = ValidateActivationEntries(catalog);

        Assert.Empty(errors);
    }

    private static WakeWordCatalog CreateCatalog(string activationLeadIn, string wakeWordName)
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
            "wake-words");

        return errors;
    }
}
