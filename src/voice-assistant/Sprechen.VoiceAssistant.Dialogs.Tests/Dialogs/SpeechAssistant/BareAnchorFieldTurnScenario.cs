using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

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
        stateTracker.BeginFieldPrompt(field.FieldGroupId);
        stateTracker.BeginListening();
        stateTracker.BeginInterpretation();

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
        var form = new FormDescriptor
        {
            FormId = FormId.From("current"),
            DisplayName = new LocalizedText { ["de"] = "Teil 1" },
            Description = new LocalizedText { ["de"] = "Teil 1" },
            LatestContractVersion = "1",
            AvailableContractVersions = ["1"]
        };

        var application = new ApplicationDescriptor
        {
            ApplicationId = "app",
            DisplayName = new LocalizedText { ["de"] = "App" },
            Description = new LocalizedText { ["de"] = "App" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            Forms = [form]
        };

        return new FormVoiceCommandContext(
            SessionIdentity: new FormVoiceCommandSessionIdentity(
                IsoCode: "de",
                ApplicationId: "app",
                FormId: "current",
                WakeWordActivationForms: anchorForms),
            Selection: new FormVoiceCommandSelectionContext(
                VoiceSettings: new VoiceDialogSettings { MaxRetries = 0 },
                Application: application,
                CompletedFormIds: ImmutableHashSet.Create<string>(StringComparer.OrdinalIgnoreCase),
                Form: form,
                Contract: contract),
            Values: new FormVoiceCommandValueSnapshot(
                ValuesByVariableId: ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase),
                SharedAdoptions: []));
    }
}
