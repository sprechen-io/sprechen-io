using Moq;
using Sprechen.Contracts.MdaFormAccess;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.App.Contracts.Services;
using Sprechen.Speech.TestDoubles;
using Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.Behavior.Tests.TestDoubles;

internal static class StudyDirectEntryTestFixture
{
    public static StudyDirectEntry Create(IFormsCatalogDataClient? formsCatalogDataClient)
    {
        return new StudyDirectEntry(
            formsCatalogDataClient ?? new FixedFormsCatalogDataClient(new FormsCatalog()),
            Mock.Of<IOperationalProbeSession>(),
            new StudyTelemetryContext());
    }
}
