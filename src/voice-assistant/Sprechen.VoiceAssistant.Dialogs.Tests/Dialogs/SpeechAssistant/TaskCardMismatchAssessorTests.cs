using Sprechen.Mda.Contracts.V1.Telemetry;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.TaskCardMismatchScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(TaskCardMismatchAssessorTests))]
public sealed class TaskCardMismatchAssessorTests
{
    [Fact]
    public void FreeTextMismatch_IsTaskCardMismatch()
    {
        Assert.Equal(
            TelemetryMismatchCodes.TaskCardMismatch,
            Assess(
                actual: "anderer Preis",
                new TaskCardMetricCriteria(
                    ProcessSubmitted: true,
                    RequiredCompleted: 1,
                    RequiredTotal: 1,
                    ValidationErrors: 0,
                    TerminationClassification: TelemetryTaskTerminationClassifications.Completed)));
    }

    [Fact]
    public void MatchingFreeTextCard_IsNone()
    {
        Assert.Equal(
            TelemetryMismatchCodes.None,
            Assess(
                actual: "Wander Pokal",
                new TaskCardMetricCriteria(
                    ProcessSubmitted: true,
                    RequiredCompleted: 1,
                    RequiredTotal: 1,
                    ValidationErrors: 0,
                    TerminationClassification: TelemetryTaskTerminationClassifications.Completed)));
    }

    [Fact]
    public void JoinedSetOfCodes_MatchesDisplayNameTarget()
    {
        Assert.Equal(
            TelemetryMismatchCodes.None,
            Assess(
                actual: "musik,weltraum,geschichte",
                new TaskCardMetricCriteria(
                    ProcessSubmitted: true,
                    RequiredCompleted: 1,
                    RequiredTotal: 1,
                    ValidationErrors: 0,
                    TerminationClassification: TelemetryTaskTerminationClassifications.Completed),
                choice: true,
                set: true));
    }

    [Fact]
    public void BooleanYesProse_MapsOntoTrue()
    {
        Assert.Equal(
            TelemetryMismatchCodes.None,
            Assess(
                actual: "true",
                new TaskCardMetricCriteria(
                    ProcessSubmitted: true,
                    RequiredCompleted: 1,
                    RequiredTotal: 1,
                    ValidationErrors: 0,
                    TerminationClassification: TelemetryTaskTerminationClassifications.Completed),
                booleanField: true));
    }
}
