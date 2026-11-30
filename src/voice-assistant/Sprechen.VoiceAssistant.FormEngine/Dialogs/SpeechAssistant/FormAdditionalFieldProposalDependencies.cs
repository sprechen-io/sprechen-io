using Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;

/// <summary>
/// Bündelt die Erkennung zusätzlich genannter Feldwerte und die Entscheidung über deren Angebot und Übernahme für den Formularablauf.
/// </summary>
/// <param name="Extractor">Erkennt Feldnamen und zugehörige Wertsegmente im Transkript.</param>
/// <param name="Policy">Steuert Vorbereitung, Übernahme und Verwerfen eines Angebots.</param>
internal sealed record FormAdditionalFieldProposalDependencies(
    IMultiSlotValueExtractor Extractor,
    FormAdditionalFieldProposalPolicy Policy)
{
    internal static FormAdditionalFieldProposalDependencies Create(
        FormDialogDefinitionState definitionState,
        FormMutableStateStore mutableState,
        FormDialogDependencies services,
        IFormTranscriptParser transcriptParser,
        IFormRuleLoopGuardFeedback loopGuardFeedback,
        int maxRuleIterations)
    {
        var extractor = new MultiSlotValueExtractor(
            services.JumpTargetResolver,
            new MultiSlotFieldValueParser(services.ValueParser, services.InputModeAvailabilityPolicy),
            definitionState.FieldsById,
            definitionState.FieldToVariableId,
            definitionState.VariablesById,
            definitionState.LocalizationResolver);
        var transactionFactory = new FormAdditionalFieldProposalTransactionFactory(
            definitionState, mutableState, transcriptParser, loopGuardFeedback, maxRuleIterations);
        var policy = new FormAdditionalFieldProposalPolicy(definitionState, mutableState, services, transactionFactory);
        return new FormAdditionalFieldProposalDependencies(extractor, policy);
    }
}
