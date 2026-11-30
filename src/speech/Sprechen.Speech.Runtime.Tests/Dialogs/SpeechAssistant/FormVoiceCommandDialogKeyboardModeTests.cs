using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogArrangementFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandDialogFixture;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.FormVoiceCommandSingleFieldContracts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormVoiceCommandDialogTestCollection))]
public sealed class FormVoiceCommandDialogKeyboardModeTests
{
    // Die zugelassene Tastaturanforderung beendet den Sprachdialog mit Feldkennung und Übergabewunsch, ohne das Formular abzusenden.
    [Fact]
    public async Task ExecuteAsync_WhenKeyboardModeIsRequested_DialogEndsWithSilentInputRequest()
    {
        var (dialog, _, tts, _, _) = await ArrangeOneFieldDialogAsync(
            () => CreateInputModeContract(InputModes.Voice, InputModes.Keyboard),
            4,
            "befehl tastatureingabe");

        var result = await ExecuteEmptySessionAsync(dialog, "de", "one-field", formId: null);

        Assert.False(result.WasSubmitted, $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.True(
            result.IsSilentInputRequested,
            $"Prompts={string.Join(" || ", tts.Calls.Select(call => call.Text))}");
        Assert.Equal("name", result.SilentInputEligibility?.FieldId);

        Assert.DoesNotContain(
            tts.Calls,
            call => call.Text.StartsWith("Für dieses Feld ist Spracheingabe deaktiviert.", StringComparison.Ordinal));
        Assert.DoesNotContain(tts.Calls, call => call.Text.Contains("nicht verfügbar", StringComparison.Ordinal));
    }
}
