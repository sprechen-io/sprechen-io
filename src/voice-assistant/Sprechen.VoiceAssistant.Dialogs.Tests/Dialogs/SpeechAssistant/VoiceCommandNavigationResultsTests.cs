using System.Collections.Immutable;
using Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class VoiceCommandNavigationResultsTests
{
    [Theory]
    [InlineData(VoiceCommandNavigationKind.BackToFormSelection, "  form  ", "form")]
    [InlineData(VoiceCommandNavigationKind.BackToAppSelection, "  form  ", "form")]
    [InlineData(VoiceCommandNavigationKind.BackToFormSelection, " ", null)]
    [InlineData(VoiceCommandNavigationKind.BackToAppSelection, null, null)]
    public void BackToPicker_PreservesDestinationContextAndValidation(
        VoiceCommandNavigationKind navigation,
        string? formId,
        string? expectedFormId)
    {
        Func<string, string?, ImmutableDictionary<string, string>, VoiceCommandDialogResult> createResult =
            navigation == VoiceCommandNavigationKind.BackToFormSelection
                ? VoiceCommandNavigationResults.BackToFormSelection
                : VoiceCommandNavigationResults.BackToAppSelection;
        var values = ImmutableDictionary<string, string>.Empty.Add("field", "value");

        var result = createResult("  application  ", formId, values);

        Assert.Equal(navigation, result.Navigation);
        Assert.True(result.WasAbandoned);
        Assert.Equal("application", result.ApplicationId);
        Assert.Equal(expectedFormId, result.FormId);
        Assert.Null(result.NavigationFormId);
        Assert.Same(values, result.ValuesByVariableId);
        Assert.Throws<ArgumentException>("applicationId", () => createResult(" ", formId, null!));
        Assert.Throws<ArgumentNullException>("valuesByVariableId", () => createResult("application", formId, null!));
    }
}
