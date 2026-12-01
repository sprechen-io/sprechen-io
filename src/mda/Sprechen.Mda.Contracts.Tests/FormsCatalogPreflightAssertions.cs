using Sprechen.Mda.Contracts.V1.Preflight;
using Xunit;

namespace Sprechen.Mda.Contracts.Tests;

internal static class FormsCatalogPreflightAssertions
{
    internal static void AssertInvalidPreflight(PreflightResult result, string code, string path, string? id = null)
    {
        Assert.False(result.Ok);
        Assert.Contains(result.Errors, error =>
            error.Code == code && error.Path == path && (id is null || error.Id == id));
    }

    internal static void AssertValidConfidenceThresholds(PreflightResult result)
    {
        Assert.True(result.Ok);
        Assert.DoesNotContain(result.Errors, error => error.Code == PreflightCodes.ErrorSettingsInvalid);
    }

    internal static void AssertNoSelectionNameErrors(PreflightResult result) =>
        Assert.DoesNotContain(result.Errors, error => IsSelectionNameError(error.Code));

    private static bool IsSelectionNameError(string code)
    {
        return code is PreflightCodes.ErrorSelectionNameEmpty
            or PreflightCodes.ErrorSelectionNameDuplicate
            or PreflightCodes.ErrorSelectionNameIntentCollision
            or PreflightCodes.ErrorSelectionNameWakeCollision;
    }
}
