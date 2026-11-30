using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.State;
using static Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant.SpeechAssistantWorkflowFixture;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SpeechAssistantWorkflowTests))]
public sealed class SpeechAssistantWorkflowSettingsTests
{
    [Fact]
    public async Task Workflow_WhenVoiceCommandChangesLanguage_RestartsDialogWithNewLanguageAndPreservedValues()
    {
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedIsoCode("de");
        userLanguageState.SetSelectedPolitenessLevel(PolitenessLevel.Formal);

        var workflow = new Mock<IUserLanguageSettingsWorkflow>(MockBehavior.Strict);
        workflow
            .Setup(owner => owner.SaveSelectedLanguageAsync("en", It.IsAny<CancellationToken>()))
            .Returns((string? isoCode, CancellationToken _) =>
            {
                userLanguageState.SetSelectedIsoCode(isoCode!);
                return ValueTask.FromResult(new UserLanguageSettings(isoCode!, userLanguageState.SelectedPolitenessLevel));
            });

        var voiceCommandDialog = new Mock<IVoiceCommandDialog>(MockBehavior.Strict);
        var resumedDialogCalled = ExpectResumedVoiceCommand(voiceCommandDialog, "en");
        var fixture = new SpeechAssistantWorkflowFixture
        {
            LanguageState = userLanguageState,
            LanguageSettings = workflow.Object,
            VoiceCommand = voiceCommandDialog.Object
        };
        var context = fixture.CreateContextWithoutSpeechInput();
        var initialState = CreateEngagedVoiceCommandState();

        await using var host = DialogHostFactory.Create<SpeechAssistantEvent>();
        await host.StartAsync(CreateFlow(context, initialState), CancellationToken.None);

        await host.DispatchToActiveAsync(
            new SpeechAssistantVoiceCommandCompletedEvent(
                VoiceCommandDialogResult.ChangeLanguage(
                    "test-app",
                    "test-form",
                    "en",
                    CreatePreservedValues())),
            DispatchMode.Enqueue,
            CancellationToken.None);

        await resumedDialogCalled.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Equal("en", userLanguageState.SelectedIsoCode);
        workflow.VerifyAll();
        voiceCommandDialog.VerifyAll();
    }

    [Fact]
    public async Task Workflow_WhenVoiceCommandChangesPoliteness_RestartsDialogWithSameLanguageAndPreservedValues()
    {
        var userLanguageState = new UserLanguageState();
        userLanguageState.SetSelectedIsoCode("de");
        userLanguageState.SetSelectedPolitenessLevel(PolitenessLevel.Formal);

        var workflow = new Mock<IUserLanguageSettingsWorkflow>(MockBehavior.Strict);
        workflow
            .Setup(owner => owner.SaveSelectedPolitenessAsync(PolitenessLevel.Informal, It.IsAny<CancellationToken>()))
            .Returns((PolitenessLevel? politenessLevel, CancellationToken _) =>
            {
                userLanguageState.SetSelectedPolitenessLevel(politenessLevel);
                return ValueTask.FromResult(new UserLanguageSettings(userLanguageState.SelectedIsoCode, politenessLevel));
            });

        var voiceCommandDialog = new Mock<IVoiceCommandDialog>(MockBehavior.Strict);
        var resumedDialogCalled = ExpectResumedVoiceCommand(voiceCommandDialog, "de");
        var fixture = new SpeechAssistantWorkflowFixture
        {
            LanguageState = userLanguageState,
            LanguageSettings = workflow.Object,
            VoiceCommand = voiceCommandDialog.Object
        };
        var context = fixture.CreateContextWithoutSpeechInput();
        var initialState = CreateEngagedVoiceCommandState();

        await using var host = DialogHostFactory.Create<SpeechAssistantEvent>();
        await host.StartAsync(CreateFlow(context, initialState), CancellationToken.None);

        await host.DispatchToActiveAsync(
            new SpeechAssistantVoiceCommandCompletedEvent(
                VoiceCommandDialogResult.ChangePoliteness(
                    "test-app",
                    "test-form",
                    PolitenessLevel.Informal,
                    CreatePreservedValues())),
            DispatchMode.Enqueue,
            CancellationToken.None);

        await resumedDialogCalled.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Equal("de", userLanguageState.SelectedIsoCode);
        Assert.Equal(PolitenessLevel.Informal, userLanguageState.SelectedPolitenessLevel);
        workflow.VerifyAll();
        voiceCommandDialog.VerifyAll();
    }

    private static Task ExpectResumedVoiceCommand(Mock<IVoiceCommandDialog> voiceCommandDialog, string isoCode)
    {
        var resumedDialogCalled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        voiceCommandDialog
            .Setup(dialog => dialog.ExecuteAsync(
                isoCode,
                "test-app",
                "test-form",
                It.Is<SpeechAssistantApplicationSessionState>(session => HasFormValue(session, "test-form", "name", "Max")),
                It.Is<IReadOnlyDictionary<string, string>>(values => HasValue(values, "name", "Max")),
                It.IsAny<CancellationToken>()))
            .Callback(() => resumedDialogCalled.TrySetResult(true))
            .ReturnsAsync(VoiceCommandDialogResult.Submitted("test-app", "test-form", CreatePreservedValues()));
        return resumedDialogCalled.Task;
    }

    private static SpeechAssistantState CreateEngagedVoiceCommandState()
    {
        return SpeechAssistantState.Initial with
        {
            Phase = SpeechAssistantPhase.Engaged,
            ActiveDialog = SpeechAssistantDialogKind.VoiceCommand,
            SelectedIsoCode = "de",
            SelectedApplicationId = "test-app",
            SelectedFormId = "test-form"
        };
    }

    private static ImmutableDictionary<string, string> CreatePreservedValues()
    {
        return ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase).Add("name", "Max");
    }

    private static bool HasFormValue(
        SpeechAssistantApplicationSessionState session,
        string formId,
        string variableId,
        string expectedValue)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentException.ThrowIfNullOrWhiteSpace(formId);
        ArgumentException.ThrowIfNullOrWhiteSpace(variableId);
        ArgumentNullException.ThrowIfNull(expectedValue);

        return session.FormsById.TryGetValue(formId, out var formSession)
            && HasValue(formSession.ValuesByVariableId, variableId, expectedValue);
    }

    private static bool HasValue(
        IReadOnlyDictionary<string, string> values,
        string variableId,
        string expectedValue)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentException.ThrowIfNullOrWhiteSpace(variableId);
        ArgumentNullException.ThrowIfNull(expectedValue);

        return values.TryGetValue(variableId, out var actualValue)
            && string.Equals(actualValue, expectedValue, StringComparison.Ordinal);
    }
}
