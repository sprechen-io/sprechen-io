using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Telemetry;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.TestDoubles;
using Sprechen.VoiceAssistant.Dialogs.Tests.Services;
using Sprechen.VoiceAssistant.EvaluationTelemetry;

using EvaluationTelemetryImpl = Sprechen.VoiceAssistant.EvaluationTelemetry.EvaluationTelemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Telemetry;

internal static class DataMemberTelemetryScenario
{
    internal static async Task AssertRefusedAsync(
        string member,
        string keyword,
        Action<IEvaluationTelemetry, EvaluationSession> act,
        bool preparedStudyRun = true)
    {
        var telemetry = CreateTelemetry(preparedStudyRun);
        var session = await telemetry.StartSessionAsync("test-app", "form-1", "de", EvaluationChannel.Voice, CancellationToken.None);

        var exception = Assert.Throws<JsonException>(() => act(telemetry, session));

        Assert.Contains("/data/" + member + " " + keyword, exception.Message, StringComparison.Ordinal);
    }

    internal static IEvaluationTelemetry CreateTelemetry(
        bool preparedStudyRun,
        IEvaluationTelemetryOutboxStore? store = null,
        CapturingLogger<EvaluationTelemetryImpl>? logger = null)
    {
        logger ??= new CapturingLogger<EvaluationTelemetryImpl>();
        var context = preparedStudyRun
            ? new TestStudyTelemetryContext("P123")
            : new TestStudyTelemetryContext(null);
        var outbox = EvaluationTelemetryTestOutboxFactory.Create(
            context, logger, new EvaluationTelemetryTestOutboxConfiguration { Store = store });
        return EvaluationTelemetryTestFixture.CreateTelemetry(logger, context, outbox);
    }
}
