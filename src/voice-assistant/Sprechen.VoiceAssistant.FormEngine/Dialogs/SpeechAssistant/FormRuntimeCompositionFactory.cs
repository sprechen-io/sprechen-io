using Sprechen.Common.Cqrs;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Localization;
using Sprechen.Speech.ModelRuntime.Services;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormEditing;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormFocus;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormPrivacy;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormRules;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormStatus;
using Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;

/// <summary>
/// Baut Definition, Zustandsspeicher, Dienste, Navigation und Befehlsausführer eines
/// Formularlaufs zusammen. Zuerst werden bekannte Anfangswerte, danach fehlende modellierte
/// Werte eingetragen.
/// </summary>
internal static class FormRuntimeCompositionFactory
{
    private const int MaxRuleIterations = 10;

    internal static FormRuntimeComposition CreateWithDefaultParser(
        FormContract contract,
        string requestedIsoCode,
        PolitenessLevel politenessLevel,
        IReadOnlyDictionary<string, string> initialValuesByVariableId)
        => Create(
            contract,
            requestedIsoCode,
            politenessLevel,
            FormTranscriptParsers.CreateDefault(new YesNoTranscriptClassifier(), new ModeledNegationParticleResolver()),
            initialValuesByVariableId);

    public static FormRuntimeComposition Create(
        FormContract contract,
        string requestedIsoCode,
        PolitenessLevel politenessLevel,
        IFormTranscriptParser transcriptParser,
        IReadOnlyDictionary<string, string> initialValuesByVariableId,
        IFormRuleLoopGuardFeedback? loopGuardFeedback = null)
    {
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(transcriptParser);
        ArgumentNullException.ThrowIfNull(initialValuesByVariableId);
        loopGuardFeedback ??= NullFormRuleLoopGuardFeedback.Instance;

        var definitionState = FormDialogDefinitionStateFactory.Create(contract, requestedIsoCode, politenessLevel);
        var mutableState = new FormMutableStateStore(
            definitionState.VariablesById.Keys.ToHashSet(),
            definitionState.FieldsById.Keys.ToHashSet(),
            definitionState.FieldGroupsById.Keys.ToHashSet());
        var navigationState = new FormDialogNavigationState(definitionState, mutableState);
        var services = FormDialogServiceFactory.Create(
            definitionState,
            mutableState,
            new FormDialogServiceDependencies(
                transcriptParser,
                mutableState,
                mutableState,
                mutableState,
                navigationState,
                navigationState),
            loopGuardFeedback,
            MaxRuleIterations);
        navigationState.Bind(services);
        var transcriptApplicator = new FormTranscriptApplicator(definitionState, mutableState, services);
        var additionalFieldProposal = FormAdditionalFieldProposalDependencies.Create(
            definitionState, mutableState, services, transcriptParser, loopGuardFeedback, MaxRuleIterations);
        var validationErrorFocus = new FormValidationErrorFocusPolicy(
            definitionState.OrderedFieldIds,
            definitionState.FieldIndexById);
        var openRequiredFieldFocus = new FormOpenRequiredFieldFocusPolicy(
            definitionState.OrderedFieldIds,
            definitionState.FieldIndexById);

        var stateAdapter = new FormDialogCqrsStateAdapter(services.CqrsProjectionService);
        var eventStore = new InMemoryEventStore();
        var navigationExecutor = new CqrsFormNavigationExecutor(
            stateAdapter,
            stateAdapter,
            eventStore,
            services.JumpTargetResolver,
            validationErrorFocus,
            new FormOpenRequiredFieldNavigationDependencies(
                services.StatusProjectionService.OpenRequiredFieldSelector,
                openRequiredFieldFocus),
            new FormFocusCommandDependencies(
                services.ValidationService,
                services.VisibilityService,
                services.Navigator,
                mutableState));
        var rulesExecutor = new CqrsFormRulesExecutor(services.RuleOrchestrationService, services.Navigator);
        var editingExecutor = new CqrsFormEditingExecutor(transcriptApplicator);
        var focusExecutor = new CqrsFormFocusExecutor(
            services.FocusedFieldSnapshotBuilder,
            services.Navigator,
            mutableState,
            definitionState,
            services.InputModeAvailabilityPolicy);
        var privacyExecutor = new CqrsFormPrivacyExecutor(services.PrivacyReadbackPolicy);
        var statusExecutor = FormStatusQueryCompositionFactory.Create(mutableState, services);

        new FormInitialRuntimeValueLoader().ApplyKnownValues(
            definitionState.VariablesById,
            mutableState,
            initialValuesByVariableId);
        FormInitialValueApplier.ApplyMissingInitialValues(definitionState.VariablesById, mutableState);

        return new FormRuntimeComposition(
            mutableState,
            definitionState,
            services,
            transcriptApplicator,
            validationErrorFocus,
            additionalFieldProposal,
            navigationExecutor,
            rulesExecutor,
            editingExecutor,
            focusExecutor,
            privacyExecutor,
            statusExecutor,
            eventStore);
    }
}
