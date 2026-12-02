using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Speech.State;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(SpeechAssistantWorkflowTests))]
public sealed class SpeechAssistantWorkflowSettingsTests
{
    private readonly UserLanguageState _userLanguageState = new();
    private readonly Mock<IVoiceCommandDialog> _voiceCommandDialog = new(MockBehavior.Strict);

    public SpeechAssistantWorkflowSettingsTests()
    {
        _userLanguageState.SetSelectedIsoCode("de");
        _userLanguageState.SetSelectedPolitenessLevel(PolitenessLevel.Formal);
    }

    [Fact]
    public async Task Workflow_WhenVoiceCommandChangesLanguage_RestartsDialogWithNewLanguageAndPreservedValues()
    {
        var workflow = SpeechAssistantServiceTestSetup.CreateSettingsWorkflow(_userLanguageState, "en");

        await using var host = DialogHostFactory.Create<SpeechAssistantEvent>();

        await RunSettingsChangeAsync(
            host,
            workflow.Object,
            VoiceCommandPreferenceResults.ChangeLanguage("test-app", "test-form", "en", CreatePreservedValues()),
            resumedIsoCode: "en");

        Assert.Equal("en", _userLanguageState.SelectedIsoCode);
        workflow.VerifyAll();
        _voiceCommandDialog.VerifyAll();
    }

    [Fact]
    public async Task Workflow_WhenVoiceCommandChangesPoliteness_RestartsDialogWithSameLanguageAndPreservedValues()
    {
        var workflow = new Mock<IUserLanguageSettingsWorkflow>(MockBehavior.Strict);
        workflow
            .Setup(owner => owner.SaveSelectedPolitenessAsync(PolitenessLevel.Informal, It.IsAny<CancellationToken>()))
            .Returns((PolitenessLevel? politenessLevel, CancellationToken _) =>
            {
                _userLanguageState.SetSelectedPolitenessLevel(politenessLevel);
                return ValueTask.FromResult(new UserLanguageSettings(_userLanguageState.SelectedIsoCode, politenessLevel));
            });

        await using var host = DialogHostFactory.Create<SpeechAssistantEvent>();

        await RunSettingsChangeAsync(
            host,
            workflow.Object,
            VoiceCommandPreferenceResults.ChangePoliteness("test-app", "test-form", PolitenessLevel.Informal, CreatePreservedValues()),
            resumedIsoCode: "de");

        Assert.Equal("de", _userLanguageState.SelectedIsoCode);
        Assert.Equal(PolitenessLevel.Informal, _userLanguageState.SelectedPolitenessLevel);
        workflow.VerifyAll();
        _voiceCommandDialog.VerifyAll();
    }

    private async Task RunSettingsChangeAsync(
        IDialogHost<SpeechAssistantEvent> host,
        IUserLanguageSettingsWorkflow workflow,
        VoiceCommandDialogResult result,
        string resumedIsoCode)
    {
        var resumedDialogCalled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ExpectResumedVoiceCommand(_voiceCommandDialog, resumedIsoCode, resumedDialogCalled);

        await SpeechAssistantWorkflowSettingsRunner.RunAsync(
            host,
            _userLanguageState,
            workflow,
            _voiceCommandDialog.Object,
            result,
            resumedDialogCalled);
    }

    private static void ExpectResumedVoiceCommand(
        Mock<IVoiceCommandDialog> voiceCommandDialog,
        string isoCode,
        TaskCompletionSource resumedDialogCalled)
    {
        voiceCommandDialog
            .Setup(dialog => dialog.ExecuteAsync(
                isoCode,
                "test-app",
                "test-form",
                It.Is<SpeechAssistantApplicationSessionState>(session => HasFormValue(session, "test-form", "name", "Max")),
                It.Is<IReadOnlyDictionary<string, string>>(values => HasValue(values, "name", "Max")),
                It.IsAny<CancellationToken>()))
            .Callback(() => resumedDialogCalled.TrySetResult())
            .ReturnsAsync(VoiceCommandLifecycleResults.Submitted("test-app", "test-form", CreatePreservedValues()));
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
