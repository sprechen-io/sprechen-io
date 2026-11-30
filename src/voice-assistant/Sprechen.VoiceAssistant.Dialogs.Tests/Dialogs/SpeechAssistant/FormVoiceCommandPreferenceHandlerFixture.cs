using System.Linq.Expressions;
using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormVoiceCommandPreferenceHandlerFixture
{
    internal Mock<IFormVoiceCommandSpeechService> SpeechService { get; } = new(MockBehavior.Strict);

    internal Mock<IEvaluationTelemetry> Telemetry { get; } = new(MockBehavior.Strict);

    internal void ExpectErrorFeedback(
        string isoCode,
        Expression<Func<string, bool>> textMatches,
        string errorCode)
    {
        SpeechService.ExpectFeedback(isoCode, textMatches);
        Telemetry.ExpectCrossGroupNavigationError(errorCode);
    }

    internal void VerifyErrorFeedback()
    {
        SpeechService.VerifyAll();
        Telemetry.VerifyAll();
    }
}
