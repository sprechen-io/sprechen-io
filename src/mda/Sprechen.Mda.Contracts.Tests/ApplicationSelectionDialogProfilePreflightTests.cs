using Sprechen.Mda.Contracts.V1.Preflight;
using static Sprechen.Mda.Contracts.Tests.FormsCatalogPreflightAssertions;
using static Sprechen.Mda.Contracts.Tests.FormsCatalogPreflightTestData;

namespace Sprechen.Mda.Contracts.Tests;

public sealed class ApplicationSelectionDialogProfilePreflightTests
{
    private const string ProfileId = "test.selection-dialog-profile";

    [Theory]
    [InlineData(-1, null, "sttMinConfidenceToAccept")]
    [InlineData(101, null, "sttMinConfidenceToAccept")]
    [InlineData(null, -1, "sttMinConfidenceToConfirm")]
    [InlineData(null, 101, "sttMinConfidenceToConfirm")]
    public void Validate_WhenConfidenceThresholdOutsidePercentRange_ReturnsError(
        int? acceptThreshold,
        int? confirmThreshold,
        string invalidProperty)
    {
        var profile = CreateSelectionDialogProfile(ProfileId, acceptThreshold, confirmThreshold);

        var result = ApplicationSelectionDialogProfilePreflight.Validate(profile);

        AssertInvalidPreflight(result, PreflightCodes.ErrorSettingsInvalid, $"$.{invalidProperty}", profile.ProfileId);
    }

    [Fact]
    public void Validate_WhenBothConfidenceThresholdsAreInverted_ReturnsError()
    {
        var profile = CreateSelectionDialogProfile(ProfileId, 64, 65);

        var result = ApplicationSelectionDialogProfilePreflight.Validate(profile);

        AssertInvalidPreflight(result, PreflightCodes.ErrorSettingsInvalid, "$.sttMinConfidenceToConfirm");
    }

    [Theory]
    [InlineData(50, null)]
    [InlineData(null, 90)]
    [InlineData(85, 65)]
    public void Validate_WhenSparseOrOrderedConfidenceThresholdsAreValid_ReturnsOk(
        int? acceptThreshold,
        int? confirmThreshold)
    {
        var profile = CreateSelectionDialogProfile(ProfileId, acceptThreshold, confirmThreshold);

        var result = ApplicationSelectionDialogProfilePreflight.Validate(profile);

        AssertValidConfidenceThresholds(result);
    }
}
