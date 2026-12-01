using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandConfirmationReaskDialogModel
{
    internal static FormContract CreateContract() => CurrentNameFieldFormContract.Create();

    internal static FormVoiceCommandContext CreateContext(FormContract contract)
        // Ohne automatisches Fortschreiten folgt die Fortsetzungsansage; die
        // kurze Stillefrist begrenzt zusätzlich das Aufnahmefenster im Test.
        => CurrentFormDialogTestContext.Create(
            contract,
            "de",
            wakeWordActivationForms: ["okay alex"],
            new VoiceDialogSettings { MaxRetries = 0, NoInputTimeoutMs = 100, AutoAdvanceAfterCommit = false });
}
