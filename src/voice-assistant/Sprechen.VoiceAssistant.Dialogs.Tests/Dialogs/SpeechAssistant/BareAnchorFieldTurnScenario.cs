using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class BareAnchorFieldTurnScenario
{
    internal static FormVoiceCommandFieldTurnContext CreateTurnContext(
        IEvaluationTelemetry telemetry,
        ImmutableArray<string> anchorForms)
    {
        var contract = NameFieldFormTestFixture.CreateMinimalContract();
        var context = CreateContext(contract, anchorForms);
        var field = NameFieldFormTestFixture.CreateFieldSnapshot(valueTypeKind: "string");
        var session = new EvaluationSession("session-bare-anchor", EvaluationChannel.Voice, "app", "app/current");
        var stateTracker = new FormVoiceCommandStateTracker(telemetry, session);
        FormVoiceCommandStateTrackerTestFixture.AdvanceToInterpretation(stateTracker, field.FieldGroupId);

        var interpreter = new Mock<IFormDialogRuntime>(MockBehavior.Strict);
        var autoHelp = new FormVoiceCommandAutoHelpTracker(
            new VoiceDialogSettings { MaxRetries = 0 },
            Mock.Of<IFormVoiceCommandPromptService>(),
            stateTracker,
            interpreter.Object,
            isoCode: "de");

        return FormVoiceCommandFieldTurnContextTestExtensions.CreateTurnContext(
            context,
            interpreter.Object,
            field,
            session,
            stateTracker,
            autoHelp,
            () => Mock.Of<IFormDialogPrivacyReadbackPolicy>());
    }

    private static FormVoiceCommandContext CreateContext(FormContract contract, ImmutableArray<string> anchorForms)
    {
        var form = FormVoiceCommandContextFixture.CreateGermanForm("current", "Teil 1");
        var application = FormVoiceCommandContextFixture.CreateGermanApplication("app", "App", form);

        return FormVoiceCommandContextFixture.CreateEmptyContext(
            new FormVoiceCommandSessionIdentity("de", "app", "current", anchorForms),
            new VoiceDialogSettings { MaxRetries = 0 },
            application,
            form,
            contract);
    }
}
