using Moq;
using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandFieldTranscriptTestField
{
    internal static async Task<FormVoiceCommandFieldTurnContext> CreateMinimalFieldTurnAsync(
        IEvaluationTelemetry telemetry,
        string sessionId,
        FormContract? contract = null,
        IFormVoiceCommandPromptService? helpPromptService = null)
    {
        contract ??= CreateMinimalContract();
        IFormDialogRuntime interpreter = new FormInterpreterRuntimeOwner(
            contract,
            requestedIsoCode: "de",
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));
        var context = CreateContext(contract);
        var field = await interpreter.GetFocusedFieldAsync();
        var session = new EvaluationSession(sessionId, EvaluationChannel.Voice, "app", "app/current");
        var stateTracker = new FormVoiceCommandStateTracker(telemetry, session);
        return FormVoiceCommandFieldTurnContextTestExtensions.CreateTurnContext(
            context,
            interpreter,
            field,
            session,
            stateTracker,
            CreateAutoHelpTracker(interpreter, helpPromptService));
    }

    private static FormVoiceCommandAutoHelpTracker CreateAutoHelpTracker(
        IFormDialogRuntime interpreter,
        IFormVoiceCommandPromptService? promptService)
    {
        return new FormVoiceCommandAutoHelpTracker(
            new VoiceDialogSettings { MaxRetries = 0 },
            promptService ?? new Mock<IFormVoiceCommandPromptService>(MockBehavior.Strict).Object,
            new Mock<IFormVoiceCommandDialogStateTracker>(MockBehavior.Loose).Object,
            interpreter,
            isoCode: "de");
    }

    internal static FormContract CreateMinimalContract(
        PrivacyClass? privacyClass = null,
        SensitiveDataPolicy? sensitiveDataPolicy = null)
        => NameFieldFormTestFixture.CreateMinimalContract(
            privacyClass: privacyClass,
            sensitiveDataPolicy: sensitiveDataPolicy);

    private static FormVoiceCommandContext CreateContext(FormContract contract)
        => NameFieldFormTestFixture.CreateContext(contract, new VoiceDialogSettings { MaxRetries = 0 }, []);
}
