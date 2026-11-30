using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.State;
using Sprechen.VoiceAssistant.Orchestration.Dialogs.SpeechAssistant.Exceptions;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SpeechAssistantServiceTestCollection))]
public sealed class SpeechAssistantServiceStudyEntryTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StartAsync_WhenStudyEntryIsBound_SpeaksAnnouncementBeforeIntroAndDispatchesStudySession(bool operational)
    {
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedIsoCode("de");
        var settingsWorkflow = SpeechAssistantServiceTestSetup.CreateSettingsWorkflow(userLanguageState, "de");
        var (studyContext, probeSession) = CreateStudyIdentity(operational);

        var spoken = new List<string>();
        var dispatched = new List<SpeechAssistantEvent>();
        var host = new Mock<IDialogHost<SpeechAssistantEvent>>(MockBehavior.Strict);
        host.Setup(h => h.StartAsync(It.IsAny<IDialogFlow<SpeechAssistantEvent>>(), It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        host.Setup(h => h.DispatchToActiveAsync(
                It.IsAny<SpeechAssistantEvent>(),
                DispatchMode.Interrupt,
                It.IsAny<CancellationToken>()))
            .Callback<SpeechAssistantEvent, DispatchMode, CancellationToken>((evt, _, _) => dispatched.Add(evt))
            .Returns(ValueTask.CompletedTask);

        var textToSpeech = new Mock<ITextToSpeechPlayer>(MockBehavior.Strict);
        textToSpeech
            .Setup(p => p.SpeakAsync(It.IsAny<string>(), "de", It.IsAny<CancellationToken>()))
            .Callback<string, string, CancellationToken>((text, _, _) => spoken.Add(text))
            .Returns(Task.CompletedTask);

        var catalog = new FormsCatalog
        {
            Applications =
            [
                new ApplicationDescriptor
                {
                    ApplicationId = "study.umfrage",
                    DisplayName = new LocalizedText { ["de"] = "Umfrage" },
                    Description = new LocalizedText { ["de"] = "Studie" },
                    SupportedLanguages = ["de"],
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

        var context = SpeechAssistantServiceTestSetup.CreateContext(
            userLanguageState,
            settingsWorkflow.Object,
            textToSpeech.Object,
            formsCatalogDataClient: new FixedFormsCatalogDataClient(catalog),
            studyTelemetryContext: studyContext,
            operationalProbeSession: probeSession);
        await using var service = new SpeechAssistantService(context, () => host.Object);
        await service.StartAsync(CancellationToken.None);

        var announcement = FormDialogFlowPromptTextResolver.GetStudyEntryStudyAnnouncementPrompt("de", "Umfrage");
        var intro = FormDialogFlowPromptTextResolver.GetSessionWakeWordIntroPrompt("de", PolitenessLevel.Formal);
        Assert.Contains("echte oder pers\u00f6nliche Daten", announcement, StringComparison.Ordinal);
        Assert.DoesNotContain("x9jdln", announcement, StringComparison.Ordinal);
        Assert.Contains(announcement, spoken);
        Assert.True(
            spoken.IndexOf(announcement) < spoken.IndexOf(intro),
            "the study announcement must be spoken before the wake-word intro");
        Assert.Equal(2, dispatched.Count);
        var bound = Assert.IsType<SpeechAssistantStudySessionBoundEvent>(dispatched[0]);
        Assert.Equal("study.umfrage", bound.Session.ApplicationId);
        Assert.Equal("hintergrund-und-setup", bound.Session.FormId);
        Assert.IsType<SpeechAssistantLanguageSelectedEvent>(dispatched[1]);
        if (operational)
        {
            Assert.Null(studyContext.ParticipantId);
            Assert.True(probeSession.Matches(probeSession.Context!.ProbeId, "B", bound.Session.ApplicationId, bound.Session.FormId));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StartAsync_WhenStudyEntryIsBoundAndCatalogHasNoStudyApplication_Throws(bool operational)
    {
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedIsoCode("de");
        var settingsWorkflow = SpeechAssistantServiceTestSetup.CreateSettingsWorkflow(userLanguageState, "de");
        var (studyContext, probeSession) = CreateStudyIdentity(operational);

        var host = new Mock<IDialogHost<SpeechAssistantEvent>>(MockBehavior.Strict);
        var context = SpeechAssistantServiceTestSetup.CreateContext(
            userLanguageState,
            settingsWorkflow.Object,
            formsCatalogDataClient: new FixedFormsCatalogDataClient(new FormsCatalog()),
            studyTelemetryContext: studyContext,
            operationalProbeSession: probeSession);

        await using var service = new SpeechAssistantService(context, () => host.Object);

        await Assert.ThrowsAsync<StudyBindFailedException>(
            () => service.StartAsync(CancellationToken.None).AsTask());
        host.Verify(
            h => h.StartAsync(It.IsAny<IDialogFlow<SpeechAssistantEvent>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static (StudyTelemetryContext StudyContext, OperationalProbeSession ProbeSession) CreateStudyIdentity(
        bool operational)
    {
        var studyContext = new StudyTelemetryContext();
        studyContext.SetStudyContext(operational ? null : "x9jdln");
        var probeSession = new OperationalProbeSession();
        if (operational)
        {
            probeSession.Request();
            probeSession.AcceptContext(new OperationalProbeContext("probe-0123456789abcdef0123456789abcdef", "B"));
        }

        return (studyContext, probeSession);
    }
}
