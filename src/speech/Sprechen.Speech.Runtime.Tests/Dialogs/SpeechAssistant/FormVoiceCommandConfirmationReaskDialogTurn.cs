using System.Collections.Immutable;
using Moq;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class FormVoiceCommandConfirmationReaskDialogTurn
{
    internal static async Task<FormVoiceCommandFieldTurnContext> CreateAsync(
        FormContract contract,
        FormVoiceCommandContext context,
        IEvaluationTelemetry telemetry)
    {
        var session = new EvaluationSession("reask-session", EvaluationChannel.Voice, "app", "app/current");
        IFormDialogRuntime interpreter = new FormInterpreterRuntimeOwner(
            contract,
            context.IsoCode,
            ImmutableDictionary.CreateRange(StringComparer.OrdinalIgnoreCase, [new KeyValuePair<string, string>("name", "max")]));
        var field = await interpreter.GetFocusedFieldAsync();
        var stateTracker = new FormVoiceCommandStateTracker(telemetry, session);
        stateTracker.BeginFieldPrompt(field.FieldGroupId);
        stateTracker.BeginListening();
        stateTracker.BeginInterpretation();
        stateTracker.BeginValidation();
        var privacy = new Mock<IFormDialogPrivacyReadbackPolicy>(MockBehavior.Loose);
        privacy.Setup(p => p.IsSpellOutAllowedInConfirmationAsync(It.IsAny<string>())).ReturnsAsync(true);
        return new FormVoiceCommandFieldTurnContext(
            context,
            interpreter,
            field,
            session,
            stateTracker,
            FormVoiceCommandFieldTurnTestSetup.CreateDefaultFeedback(
                new FormVoiceCommandAutoHelpTracker(
                    context.VoiceSettings,
                    Mock.Of<IFormVoiceCommandPromptService>(),
                    Mock.Of<IFormVoiceCommandDialogStateTracker>(),
                    interpreter,
                    context.IsoCode)),
            privacy.Object);
    }
}
