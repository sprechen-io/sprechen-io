using Sprechen.Mda.Contracts.V1.Telemetry;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.TaskCardMismatchScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(TaskCardMismatchAssessorTests))]
public sealed class TaskCardMismatchPrecedenceTests
{
    [Fact]
    public void TechnicalFailure_OutranksEveryCardMismatch()
    {
        Assert.Equal(
            TelemetryMismatchCodes.NotAssessed,
            Assess(
                actual: "anderer Preis",
                new TaskCardMetricCriteria(
                    ProcessSubmitted: true,
                    RequiredCompleted: 0,
                    RequiredTotal: 1,
                    ValidationErrors: 2,
                    TerminationClassification: TelemetryTaskTerminationClassifications.TechnicalFailure)));
    }

    [Fact]
    public void StudyDirectedAbort_OutranksEveryCardMismatch()
    {
        Assert.Equal(
            TelemetryMismatchCodes.NotAssessed,
            Assess(
                actual: "anderer Preis",
                new TaskCardMetricCriteria(
                    ProcessSubmitted: true,
                    RequiredCompleted: 1,
                    RequiredTotal: 1,
                    ValidationErrors: 0,
                    TerminationClassification: TelemetryTaskTerminationClassifications.StudyDirectedAbort)));
    }

    [Fact]
    public void MissingRequired_OutranksATaskCardMismatch()
    {
        Assert.Equal(
            TelemetryMismatchCodes.MissingRequired,
            Assess(
                actual: "anderer Preis",
                new TaskCardMetricCriteria(
                    ProcessSubmitted: true,
                    RequiredCompleted: 0,
                    RequiredTotal: 1,
                    ValidationErrors: 0,
                    TerminationClassification: TelemetryTaskTerminationClassifications.Completed)));
    }

    [Fact]
    public void WrongFieldClass_OutranksATaskCardMismatch()
    {
        Assert.Equal(
            TelemetryMismatchCodes.WrongFieldClass,
            Assess(
                actual: "green",
                new TaskCardMetricCriteria(
                    ProcessSubmitted: true,
                    RequiredCompleted: 1,
                    RequiredTotal: 1,
                    ValidationErrors: 0,
                    TerminationClassification: TelemetryTaskTerminationClassifications.Completed),
                choice: true));
    }

    [Fact]
    public void WrongDependencyState_OutranksATaskCardMismatch()
    {
        Assert.Equal(
            TelemetryMismatchCodes.WrongDependencyState,
            Assess(
                actual: "anderer Preis",
                new TaskCardMetricCriteria(
                    ProcessSubmitted: true,
                    RequiredCompleted: 1,
                    RequiredTotal: 1,
                    ValidationErrors: 0,
                    TerminationClassification: TelemetryTaskTerminationClassifications.Completed),
                answerRelevant: false));
    }

    [Fact]
    public void OpenValidationError_OutranksATaskCardMismatch()
    {
        Assert.Equal(
            TelemetryMismatchCodes.ValidationErrorOpen,
            Assess(
                actual: "anderer Preis",
                new TaskCardMetricCriteria(
                    ProcessSubmitted: true,
                    RequiredCompleted: 1,
                    RequiredTotal: 1,
                    ValidationErrors: 1,
                    TerminationClassification: TelemetryTaskTerminationClassifications.Completed)));
    }

    [Fact]
    public void MatchingCardThatWasNotSubmitted_IsNotSubmitted()
    {
        Assert.Equal(
            TelemetryMismatchCodes.NotSubmitted,
            Assess(
                actual: "Wander Pokal",
                new TaskCardMetricCriteria(
                    ProcessSubmitted: false,
                    RequiredCompleted: 1,
                    RequiredTotal: 1,
                    ValidationErrors: 0,
                    TerminationClassification: TelemetryTaskTerminationClassifications.ParticipantCancelled)));
    }

    [Fact]
    public void RuntimeNeverEmitsAbortedOrUnclear()
    {
        foreach (var code in new[]
        {
            Assess("anderer Preis", new TaskCardMetricCriteria(true, 1, 1, 0, TelemetryTaskTerminationClassifications.Completed)),
            Assess("Wander Pokal", new TaskCardMetricCriteria(true, 1, 1, 0, TelemetryTaskTerminationClassifications.Completed)),
            Assess("Wander Pokal", new TaskCardMetricCriteria(false, 1, 1, 0, TelemetryTaskTerminationClassifications.ParticipantCancelled)),
            Assess("anderer Preis", new TaskCardMetricCriteria(true, 0, 1, 0, TelemetryTaskTerminationClassifications.Completed)),
            Assess("anderer Preis", new TaskCardMetricCriteria(true, 1, 1, 0, TelemetryTaskTerminationClassifications.TechnicalFailure)),
        })
        {
            Assert.NotEqual(TelemetryMismatchCodes.Aborted, code);
            Assert.NotEqual(TelemetryMismatchCodes.Unclear, code);
        }
    }
}
