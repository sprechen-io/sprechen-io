using Sprechen.Contracts.MdaFormAccess;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.TestDoubles;
using Sprechen.VoiceAssistant.EvaluationTelemetry;
using Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class StudyDirectEntryTestFixture
{
    public static StudyDirectEntry Create(
        IFormsCatalogDataClient? formsCatalogDataClient,
        IOperationalProbeSession? operationalProbeSession,
        IStudyTelemetryContext? studyTelemetryContext)
    {
        return new StudyDirectEntry(
            formsCatalogDataClient ?? new FixedFormsCatalogDataClient(new FormsCatalog()),
            operationalProbeSession ?? new OperationalProbeSession(),
            studyTelemetryContext ?? new StudyTelemetryContext());
    }
}
