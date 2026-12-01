using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;

namespace Sprechen.Speech.Runtime.Tests.Dialogs.SpeechAssistant;

internal static class SpellingFormTestContext
{
    public static IFormDialogRuntime CreateInterpreter(FormVoiceCommandContext context)
        => new FormInterpreterRuntimeOwner(
            context.Contract,
            context.IsoCode,
            ImmutableDictionary.Create<string, string>(StringComparer.OrdinalIgnoreCase));

    public static FormVoiceCommandStateTracker StartFieldListening(
        IEvaluationTelemetry telemetry,
        EvaluationSession session)
    {
        var tracker = new FormVoiceCommandStateTracker(telemetry, session);
        tracker.BeginFieldPrompt("main");
        tracker.BeginListening();
        return tracker;
    }

    public static FormVoiceCommandContext CreateContext(
        PrivacyClass? privacyClass,
        string isoCode,
        VoiceDialogSettings? voiceSettings = null)
        => CurrentFormDialogTestContext.Create(
            CreateContract(privacyClass),
            isoCode,
            wakeWordActivationForms: ["okay"],
            voiceSettings ?? new VoiceDialogSettings());

    private static FormContract CreateContract(PrivacyClass? privacyClass)
    {
        var contract = CurrentNameFieldFormContract.Create();
        contract.DisplayName = new LocalizedText
        {
            ["de"] = "Teil 1", ["en"] = "Part 1", ["fr"] = "Partie 1", ["es"] = "Parte 1", ["it"] = "Parte 1"
        };

        var variable = contract.Variables[0];
        variable.PrivacyClass = privacyClass;
        variable.SensitiveDataPolicy = privacyClass == PrivacyClass.Sensitive
            ? new SensitiveDataPolicy { ReadbackPolicy = SensitiveDataPolicyDefaults.ReadbackOptInRequired }
            : null;

        var field = contract.Fields[0];
        field.Label = new LocalizedText
        {
            ["de"] = "Name", ["en"] = "Name", ["fr"] = "Nom", ["es"] = "Nombre", ["it"] = "Nome"
        };
        field.PreferredInputModes = [InputModes.Spelling];
        contract.FieldGroups[0].Title = new LocalizedText
        {
            ["de"] = "Main", ["en"] = "Main", ["fr"] = "Main", ["es"] = "Main", ["it"] = "Main"
        };
        return contract;
    }
}
