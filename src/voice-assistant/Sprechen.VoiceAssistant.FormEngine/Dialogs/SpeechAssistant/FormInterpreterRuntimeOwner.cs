using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormSurfaces;
using Sprechen.Mda.Contracts.V1.Localization;
using Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;

namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;

/// <summary>
/// Verbindet die Schnittstellen des Formularlaufs mit seinen Diensten und Befehlszugängen.
/// </summary>
internal sealed class FormInterpreterRuntimeOwner :
    IFormDialogRuntime,
    IFormDialogPrivacyReadbackPolicy,
    IFormDialogAdditionalFieldProposalRuntime
{
    private readonly FormDialogRuntimeOwnedPorts _ports;

    internal FormRuntimeComposition Composition { get; }

    internal FormDialogDependencies Services => Composition.Services;

    internal FormMutableStateStore MutableState => Composition.MutableState;

    internal FormInterpreterRuntimeOwner(
        FormContract contract,
        string requestedIsoCode,
        IReadOnlyDictionary<string, string> initialValuesByVariableId)
        : this(contract, requestedIsoCode, initialValuesByVariableId, PolitenessLevel.Formal)
    {
    }

    internal FormInterpreterRuntimeOwner(
        FormContract contract,
        string requestedIsoCode,
        IReadOnlyDictionary<string, string> initialValuesByVariableId,
        PolitenessLevel politenessLevel)
        : this(FormRuntimeCompositionFactory.CreateWithDefaultParser(
            contract, requestedIsoCode, politenessLevel, initialValuesByVariableId))
    {
    }

    internal FormInterpreterRuntimeOwner(
        FormContract contract,
        string requestedIsoCode,
        IReadOnlyDictionary<string, string> initialValuesByVariableId,
        IFormTranscriptParser transcriptParser)
        : this(contract, requestedIsoCode, initialValuesByVariableId, transcriptParser, PolitenessLevel.Formal)
    {
    }

    internal FormInterpreterRuntimeOwner(
        FormContract contract,
        string requestedIsoCode,
        IReadOnlyDictionary<string, string> initialValuesByVariableId,
        IFormTranscriptParser transcriptParser,
        PolitenessLevel politenessLevel,
        string? sessionId = null)
        : this(
            FormRuntimeCompositionFactory.Create(
                contract, requestedIsoCode, politenessLevel, transcriptParser, initialValuesByVariableId),
            sessionId)
    {
    }

    internal FormInterpreterRuntimeOwner(FormRuntimeComposition composition, string? sessionId = null)
    {
        Composition = composition;
        _ports = new FormDialogRuntimeOwnedPorts(composition, this, this, sessionId);
        composition.InitializeFocusAndRules();
    }

    public FormContract Contract => Composition.DefinitionState.Contract;

    public PolitenessLevel PolitenessLevel => Composition.DefinitionState.PolitenessLevel;

    public Task<ImmutableDictionary<string, string>> GetValuesSnapshotAsync()
        => Composition.StatusExecutor.GetValuesSnapshotAsync();

    public Task<ImmutableDictionary<string, FormSurfaceFieldValue>> GetSurfaceFieldValuesAsync()
        => _ports.GetSurfaceFieldValuesAsync();

    public IFormDialogSilentInput SilentInput => _ports;

    public Task<string?> GetFocusedFieldIdAsync()
        => _ports.GetFocusedFieldIdAsync();

    public Task<FormFieldSnapshot> GetFocusedFieldAsync()
        => Composition.FocusExecutor.GetFocusedFieldAsync();

    public Task<FormDiscoverySnapshot> GetDiscoverySnapshotAsync()
        => Composition.StatusExecutor.GetDiscoverySnapshotAsync();

    public Task<FormStatusSnapshot> GetStatusSnapshotAsync()
        => Composition.StatusExecutor.GetStatusSnapshotAsync();

    public Task<FormDetailedStatusSnapshot> GetDetailedStatusSnapshotAsync()
        => Composition.StatusExecutor.GetDetailedStatusSnapshotAsync();

    public Task<ImmutableArray<FormSummaryItem>> BuildSummaryItemsAsync()
        => Composition.StatusExecutor.BuildSummaryItemsAsync();

    public Task<bool> TryMoveFocusNextAsync()
        => _ports.TryMoveFocusNextAsync();

    public Task<bool> TryMoveFocusBackAsync()
        => _ports.TryMoveFocusBackAsync();

    public Task<FormJumpToResult> TryJumpToAsync(string target)
        => _ports.TryJumpToAsync(target);

    public Task<bool> TryNavigateToFieldGroupAsync(string fieldGroupId)
        => _ports.TryNavigateToFieldGroupAsync(fieldGroupId);

    public Task<FormInputResult> TryApplyTranscriptAsync(string transcript)
        => Composition.EditingExecutor.ApplyTranscriptAsync(transcript);

    public Task<FormInputResult> TryApplyComposedValueAsync(string composedValue)
        => Composition.EditingExecutor.ApplyComposedValueAsync(composedValue);

    internal ImmutableArray<FormAdditionalFieldValueCandidate> ExtractAdditionalFieldCandidates(string transcript)
        => _ports.ExtractAdditionalFieldCandidates(transcript);

    public Task<ImmutableArray<FormAdditionalFieldValueCandidate>> ExtractAdditionalFieldCandidatesAsync(string transcript)
        => Task.FromResult(ExtractAdditionalFieldCandidates(transcript));

    public Task<FormAdditionalFieldProposalPreparation> PrepareAdditionalFieldProposalAsync(
        FormAdditionalFieldValueCandidate candidate)
        => Task.FromResult(_ports.PrepareAdditionalFieldProposal(candidate));

    public Task<FormAdditionalFieldValueAdoptionResult> CommitAdditionalFieldProposalAsync(
        FormAdditionalFieldProposalCommitToken commitToken)
        => Task.FromResult(_ports.CommitAdditionalFieldProposal(commitToken));

    public Task AbandonAdditionalFieldProposalAsync(FormAdditionalFieldProposalCommitToken commitToken)
    {
        _ports.AbandonAdditionalFieldProposal(commitToken);
        return Task.CompletedTask;
    }

    public Task<ImmutableArray<FormConstraintViolation>> ValidateAllAsync()
        => Composition.StatusExecutor.ValidateAllAsync();

    public Task<FormConstraintViolation?> TryFocusNextErrorAsync()
        => Composition.NavigationExecutor.FocusNextErrorAsync();

    public Task<FocusNextOpenRequiredFieldResult> TryFocusNextOpenRequiredFieldAsync()
        => Composition.NavigationExecutor.FocusNextOpenRequiredFieldAsync();

    public Task<ImmutableArray<string>> TryApplySubmitAttemptRulesAsync()
        => Composition.RulesExecutor.ApplySubmitAttemptRulesAsync();

    public Task<ImmutableArray<string>> TryApplyEnterFieldGroupRulesAsync()
        => Composition.RulesExecutor.ApplyEnterFieldGroupRulesAsync();

    public Task<bool> TrySetFocusToFieldIdAsync(string fieldId)
        => Composition.FocusExecutor.SetFocusToFieldIdAsync(fieldId);

    public Task<bool> TrySetFocusedFieldInputModeAsync(string inputMode)
        => Composition.FocusExecutor.SetFocusedFieldInputModeAsync(inputMode);

    public Task<FormFieldInputModeAvailability> GetFocusedFieldInputModeAvailabilityAsync(string inputMode)
        => Composition.FocusExecutor.GetFocusedFieldInputModeAvailabilityAsync(inputMode);

    public Task RecordDeniedFieldTurnAnnouncementAsync()
        => Composition.FocusExecutor.RecordDeniedFieldTurnAnnouncementAsync();

    public Task<bool> HasDeniedFieldTurnAnnouncementAsync()
        => Composition.FocusExecutor.HasDeniedFieldTurnAnnouncementAsync();

    public Task<VoiceInputAllowedResult> IsVoiceInputAllowedAsync(string variableId)
        => Composition.PrivacyExecutor.IsVoiceInputAllowedAsync(variableId);

    public Task<VoiceInputAllowedResult> ShouldOfferSilentInputOptionAsync(string variableId)
        => Composition.PrivacyExecutor.ShouldOfferSilentInputOptionAsync(variableId);

    public Task<bool> RequiresReadbackOptInAsync(string variableId)
        => Composition.PrivacyExecutor.RequiresReadbackOptInAsync(variableId);

    public Task<bool> CanSpeakValueInConfirmationAsync(string variableId, bool explicitOptIn)
        => Composition.PrivacyExecutor.CanSpeakValueInConfirmationAsync(variableId, explicitOptIn);

    public Task<bool> IsSpellOutAllowedInConfirmationAsync(string variableId)
        => Composition.PrivacyExecutor.IsSpellOutAllowedInConfirmationAsync(variableId);

    public Task<string> BuildMaskedReadbackAsync(string variableId, string value, string isoCode)
        => Composition.PrivacyExecutor.BuildMaskedReadbackAsync(variableId, value, isoCode);
}
