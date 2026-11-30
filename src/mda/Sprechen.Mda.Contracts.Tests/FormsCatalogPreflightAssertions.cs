using Sprechen.Mda.Contracts.V1.Preflight;
using Xunit;

namespace Sprechen.Mda.Contracts.Tests;

internal static class FormsCatalogPreflightAssertions
{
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
