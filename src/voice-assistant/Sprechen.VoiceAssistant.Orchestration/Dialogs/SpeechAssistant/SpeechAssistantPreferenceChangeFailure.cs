using Microsoft.Extensions.Logging;
using Sprechen.Speech.App.Contracts.Services;

namespace Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

internal static class SpeechAssistantPreferenceChangeFailure
{
    internal static async ValueTask ReportAsync(
        SpeechAssistantInteractionDependencies interaction,
        string correlationId,
        SpeechAssistantTraceScope scope,
        SpeechErrorCode errorCode,
        string message,
        Exception exception)
    {
        interaction.Logger.LogDebug(exception, message);
        await interaction.SpeechAssistantTrace
            .WriteIfConfiguredAsync(
                correlationId,
                scope,
                SpeechAssistantTraceLevel.Error,
                message,
                SpeechAssistantTerminalCancellation.ForRequiredTerminalWork())
            .ConfigureAwait(false);
        await interaction.SpeechInteractionSignals
            .ReportFailureAsync(errorCode, message)
            .ConfigureAwait(false);
    }
}
