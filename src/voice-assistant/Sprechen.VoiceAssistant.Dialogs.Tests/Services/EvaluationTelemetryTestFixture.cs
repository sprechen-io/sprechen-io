using Microsoft.Extensions.Logging;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Telemetry;

using EvaluationTelemetryImpl = Sprechen.VoiceAssistant.EvaluationTelemetry.EvaluationTelemetry;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Services;

internal static class EvaluationTelemetryTestFixture
{
    internal static (IEvaluationTelemetry Telemetry, CapturingLogger<EvaluationTelemetryImpl> Logger) CreateCapture(
        IStudyTelemetryContext? studyTelemetryContext = null)
    {
        var logger = new CapturingLogger<EvaluationTelemetryImpl>();
        var telemetry = CreateTelemetry(logger, studyTelemetryContext);
        return (telemetry, logger);
    }

    internal static async Task<(IEvaluationTelemetry Telemetry, EvaluationSession Session, CapturingLogger<EvaluationTelemetryImpl> Logger)>
        StartCapturedSessionAsync(
            EvaluationChannel channel,
            string formId = "form-1",
            IStudyTelemetryContext? studyTelemetryContext = null)
    {
        var (telemetry, logger) = CreateCapture(studyTelemetryContext);
        var session = await StartSessionAsync(telemetry, channel, formId);
        return (telemetry, session, logger);
    }

    internal static Task<EvaluationSession> StartSessionAsync(
        IEvaluationSessionTelemetry telemetry,
        EvaluationChannel channel,
        string formId = "form-1")
        => telemetry.StartSessionAsync("test-app", formId, "de", channel, CancellationToken.None);

    internal static IEvaluationTelemetry CreateTelemetry(
        ILogger<EvaluationTelemetryImpl> logger,
        IStudyTelemetryContext? studyTelemetryContext = null,
        EvaluationTelemetryTaskOutbox? taskOutbox = null)
    {
        ArgumentNullException.ThrowIfNull(logger);

        var context = studyTelemetryContext ?? new TestStudyTelemetryContext(null);
        var listeningAttempts = new EvaluationTelemetryListeningAttempts();
        var sessionStateStore = new EvaluationTelemetrySessionStateStore(listeningAttempts);
        var envelopeEmitter = EvaluationTelemetryTestOutboxFactory.CreateEnvelopeEmitter(context, logger, taskOutbox);
        var sessionPayloads = new EvaluationSessionTelemetryPayloads();
        var fieldPayloads = new EvaluationFieldTelemetryPayloads();
        var statusPayloads = new EvaluationStatusTelemetryPayloads();
        var commandPayloads = new EvaluationCommandTelemetryPayloads();
        var pacingPayloads = new EvaluationConversationalPacingTelemetryPayloads();
        var pacingTelemetry = new EvaluationConversationalPacingTelemetry(
            listeningAttempts,
            envelopeEmitter,
            pacingPayloads,
            context);
        var detailedStatusChangeDetector = new EvaluationTelemetryDetailedStatusChangeDetector(statusPayloads);

        return new EvaluationTelemetryImpl(
            new EvaluationSessionTelemetry(
                context,
                sessionStateStore,
                envelopeEmitter,
                sessionPayloads,
                pacingTelemetry),
            new EvaluationFormTelemetry(
                sessionStateStore,
                envelopeEmitter,
                fieldPayloads,
                statusPayloads,
                pacingTelemetry,
                detailedStatusChangeDetector),
            new EvaluationCommandTelemetry(
                envelopeEmitter,
                commandPayloads,
                pacingTelemetry));
    }

    internal static string AssertEventData(CapturingLogEntry entry, string eventName)
    {
        Assert.Equal(eventName, entry.Values["event"]);
        return Assert.IsType<string>(entry.Values["data"]);
    }

    internal static string AssertEventData(
        IReadOnlyList<CapturingLogEntry> entries,
        int expectedCount,
        int eventIndex,
        string eventName)
    {
        Assert.Equal(expectedCount, entries.Count);
        return AssertEventData(entries[eventIndex], eventName);
    }

    internal static JsonDocument ParseEventData(CapturingLogEntry entry, string eventName)
        => JsonDocument.Parse(AssertEventData(entry, eventName));

    internal static JsonDocument ParseEventData(
        IReadOnlyList<CapturingLogEntry> entries,
        int expectedCount,
        int eventIndex,
        string eventName)
        => JsonDocument.Parse(AssertEventData(entries, expectedCount, eventIndex, eventName));

    internal static void AssertJsonObjectPropertyNames(JsonElement element, params string[] expectedPropertyNames)
    {
        Assert.Equal(JsonValueKind.Object, element.ValueKind);

        var actualPropertyNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            actualPropertyNames.Add(property.Name);
        }

        // canonical_transitions wird bei jedem Nutzdatenobjekt erwartet. Die Aufrufer nennen
        // nur zusätzliche ereignisspezifische Felder; die Anzahlprüfung weist weitere Felder zurück.
        Assert.Contains(TelemetryPayloadProperties.CanonicalTransitions, actualPropertyNames);

        Assert.Equal(expectedPropertyNames.Length + 1, actualPropertyNames.Count);
        foreach (var expectedPropertyName in expectedPropertyNames)
        {
            Assert.Contains(expectedPropertyName, actualPropertyNames);
        }
    }

    internal static void AssertEventSequence(
        IReadOnlyList<CapturingLogEntry> entries,
        int startIndex,
        params string[] expectedEventNames)
    {
        Assert.Equal(startIndex + expectedEventNames.Length, entries.Count);
        for (var index = 0; index < expectedEventNames.Length; index++)
        {
            Assert.Equal(expectedEventNames[index], entries[startIndex + index].Values["event"]);
        }
    }

    internal static void AssertPacingSignal(JsonElement payload, string expectedSignalType, params string[] otherProperties)
    {
        AssertJsonObjectPropertyNames(payload, ["signal_type", .. otherProperties]);
        Assert.Equal(expectedSignalType, payload.GetProperty("signal_type").GetString());
    }

    // Die Schrittzahl wird aus unterschiedlichen Übergangsschlüsseln abgeleitet.
    // Der Schlüssel enthält Kennungen des Ereignisses, Zustandsversion und Übergangsmerkmale.
    internal static int DeduplicatedStepCount(IReadOnlyList<CapturingLogEntry> entries)
    {
        var keys = new List<string>();
        foreach (var entry in entries)
        {
            using var document = JsonDocument.Parse(Assert.IsType<string>(entry.Values["data"]));
            foreach (var transition in document.RootElement.GetProperty("canonical_transitions").EnumerateArray())
            {
                keys.Add(TelemetryCanonicalTransition.BuildDeduplicationKey(
                    Assert.IsType<string>(entry.Values["participant_id"]),
                    Assert.IsType<string>(entry.Values["application_id"]),
                    Assert.IsType<string>(entry.Values["condition"]),
                    Assert.IsType<string>(entry.Values["task_id"]),
                    Assert.IsType<int>(entry.Values["state_version"]),
                    new TelemetryCanonicalTransition(
                        transition.GetProperty("canonical_class").GetString()!,
                        transition.GetProperty("scope").GetString()!,
                        transition.GetProperty("object_id").GetString()!,
                        transition.GetProperty("resulting_state").GetString()!)));
            }
        }

        return TelemetryCanonicalTransitionProjection.CountDeduplicated(keys);
    }
}
