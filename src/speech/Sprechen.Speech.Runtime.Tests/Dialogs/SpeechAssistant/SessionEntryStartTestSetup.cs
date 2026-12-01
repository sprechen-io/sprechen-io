using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SessionEntryStartTestSetup
{
    public static ISpeechInteractionSignals CreateSignals()
        => SpeechInteractionSignalsTestFactory.Create(Mock.Of<IClientMessageBus>());

    public static SpeechAssistantContext CreateContext(
        ISpeechInteractionSignals signals,
        SpeechAssistantSetupDependencies setup,
        SpeechAssistantTestCapture capture,
        ITextToSpeechPlayer textToSpeech)
    {
        return SpeechAssistantContextTestFactory.Create(
            signals,
            setup,
            capture,
            new(textToSpeech, Mock.Of<IEarconPlayer>()),
            SpeechAssistantContextTestFactory.CreateWakeDetection(Mock.Of<IWakeWordProvider>()),
            SpeechAssistantContextTestFactory.CreateDialogs(
                new NoOpFormsCatalogDialog(),
                new NoOpFormSelectionDialog(),
                Mock.Of<IVoiceCommandDialog>()),
            new(NullLogger<SpeechAssistantService>.Instance));
    }

    public static FormsCatalog CreateStudyCatalog()
    {
        return new FormsCatalog
        {
            Applications =
            [
                new ApplicationDescriptor
                {
                    ApplicationId = "study.umfrage",
                    DisplayName = new LocalizedText
                    {
                        ["de"] = "Umfrage",
                        ["en"] = "Survey",
                        ["fr"] = "Enquête",
                        ["es"] = "Encuesta",
                        ["it"] = "Sondaggio"
                    },
                    Description = new LocalizedText { ["de"] = "Studie" },
                    SupportedLanguages = ["de", "en", "fr", "es", "it"],
                    DefaultLanguage = "de",
                    IsStudyApplication = true,
                    Forms =
                    [
                        new FormDescriptor
                        {
                            FormId = FormId.From("hintergrund-und-setup"),
                            DisplayName = new LocalizedText { ["de"] = "Quizabend" },
                            Description = new LocalizedText { ["de"] = "Form" },
                            LatestContractVersion = "1",
                            AvailableContractVersions = ["1"],
                            Sequence = 1
                        }
                    ]
                }
            ]
        };
    }
}
