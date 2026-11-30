using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.FormSurfaces;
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

    FormContract IFormDialogRuntimeState.Contract => Composition.Contract;

    PolitenessLevel IFormDialogRuntimeState.PolitenessLevel => Composition.PolitenessLevel;

    Task<ImmutableDictionary<string, string>> IFormDialogTrustedValueState.GetValuesSnapshotAsync()
        => Composition.GetValuesSnapshotAsync();

    Task<ImmutableDictionary<string, FormSurfaceFieldValue>> IFormDialogSurfaceState.GetSurfaceFieldValuesAsync()
        => _ports.GetSurfaceFieldValuesAsync();

    IFormDialogSilentInput IFormDialogRuntime.SilentInput => _ports;

    Task<string?> IFormDialogSurfaceState.GetFocusedFieldIdAsync()
        => _ports.GetFocusedFieldIdAsync();

    Task<FormFieldSnapshot> IFormDialogRuntimeState.GetFocusedFieldAsync()
        => Composition.GetFocusedFieldAsync();

    Task<FormDiscoverySnapshot> IFormDialogRuntimeState.GetDiscoverySnapshotAsync()
        => Composition.GetDiscoverySnapshotAsync();

    Task<FormStatusSnapshot> IFormDialogRuntimeState.GetStatusSnapshotAsync()
        => Composition.GetStatusSnapshotAsync();

    Task<FormDetailedStatusSnapshot> IFormDialogSurfaceState.GetDetailedStatusSnapshotAsync()
        => Composition.GetDetailedStatusSnapshotAsync();

    Task<ImmutableArray<FormSummaryItem>> IFormDialogRuntimeState.BuildSummaryItemsAsync()
        => Composition.BuildSummaryItemsAsync();

    Task<bool> IFormDialogRuntimeNavigation.TryMoveFocusNextAsync()
        => _ports.TryMoveFocusNextAsync();

    Task<bool> IFormDialogRuntimeNavigation.TryMoveFocusBackAsync()
        => _ports.TryMoveFocusBackAsync();

    Task<FormJumpToResult> IFormDialogRuntimeNavigation.TryJumpToAsync(string target)
        => _ports.TryJumpToAsync(target);

    Task<bool> IFormDialogRuntimeNavigation.TryNavigateToFieldGroupAsync(string fieldGroupId)
        => _ports.TryNavigateToFieldGroupAsync(fieldGroupId);

    Task<FormInputResult> IFormDialogValueCaptureInput.TryApplyTranscriptAsync(string transcript)
        => Composition.ApplyTranscriptAsync(transcript);

    Task<FormInputResult> IFormDialogValueCaptureInput.TryApplyComposedValueAsync(string composedValue)
        => Composition.ApplyComposedValueAsync(composedValue);

    Task<ImmutableArray<FormAdditionalFieldValueCandidate>> IFormDialogAdditionalFieldProposalRuntime.ExtractAdditionalFieldCandidatesAsync(
        string transcript)
        => Task.FromResult(_ports.ExtractAdditionalFieldCandidates(transcript));

    Task<FormAdditionalFieldProposalPreparation> IFormDialogAdditionalFieldProposalRuntime.PrepareAdditionalFieldProposalAsync(
        FormAdditionalFieldValueCandidate candidate)
        => Task.FromResult(_ports.PrepareAdditionalFieldProposal(candidate));

    Task<FormAdditionalFieldValueAdoptionResult> IFormDialogAdditionalFieldProposalRuntime.CommitAdditionalFieldProposalAsync(
        FormAdditionalFieldProposalCommitToken commitToken)
        => Task.FromResult(_ports.CommitAdditionalFieldProposal(commitToken));

    Task IFormDialogAdditionalFieldProposalRuntime.AbandonAdditionalFieldProposalAsync(FormAdditionalFieldProposalCommitToken commitToken)
    {
        _ports.AbandonAdditionalFieldProposal(commitToken);
        return Task.CompletedTask;
    }

    Task<ImmutableArray<FormConstraintViolation>> IFormDialogValidationInput.ValidateAllAsync()
        => Composition.ValidateAllAsync();

    Task<FormConstraintViolation?> IFormDialogValidationInput.TryFocusNextErrorAsync()
        => Composition.FocusNextErrorAsync();

    Task<FocusNextOpenRequiredFieldResult> IFormDialogRuntimeNavigation.TryFocusNextOpenRequiredFieldAsync()
        => Composition.FocusNextOpenRequiredFieldAsync();

    Task<ImmutableArray<string>> IFormDialogValidationInput.TryApplySubmitAttemptRulesAsync()
        => Composition.ApplySubmitAttemptRulesAsync();

    Task<ImmutableArray<string>> IFormDialogValidationInput.TryApplyEnterFieldGroupRulesAsync()
        => Composition.ApplyEnterFieldGroupRulesAsync();

    Task<bool> IFormDialogValueCaptureInput.TrySetFocusToFieldIdAsync(string fieldId)
        => Composition.SetFocusToFieldIdAsync(fieldId);

    Task<bool> IFormDialogValueCaptureInput.TrySetFocusedFieldInputModeAsync(string inputMode)
        => Composition.SetFocusedFieldInputModeAsync(inputMode);

    Task<FormFieldInputModeAvailability> IFormDialogInputModePolicyInput.GetFocusedFieldInputModeAvailabilityAsync(string inputMode)
        => Composition.GetFocusedFieldInputModeAvailabilityAsync(inputMode);

    Task IFormDialogInputModePolicyInput.RecordDeniedFieldTurnAnnouncementAsync()
        => Composition.RecordDeniedFieldTurnAnnouncementAsync();

    Task<bool> IFormDialogInputModePolicyInput.HasDeniedFieldTurnAnnouncementAsync()
        => Composition.HasDeniedFieldTurnAnnouncementAsync();

    Task<VoiceInputAllowedResult> IFormDialogPrivacyReadbackPolicy.IsVoiceInputAllowedAsync(string variableId)
        => Composition.IsVoiceInputAllowedAsync(variableId);

    Task<VoiceInputAllowedResult> IFormDialogPrivacyReadbackPolicy.ShouldOfferSilentInputOptionAsync(string variableId)
        => Composition.ShouldOfferSilentInputOptionAsync(variableId);

    Task<bool> IFormDialogPrivacyReadbackPolicy.RequiresReadbackOptInAsync(string variableId)
        => Composition.RequiresReadbackOptInAsync(variableId);

    Task<bool> IFormDialogPrivacyReadbackPolicy.CanSpeakValueInConfirmationAsync(string variableId, bool explicitOptIn)
        => Composition.CanSpeakValueInConfirmationAsync(variableId, explicitOptIn);

    Task<bool> IFormDialogPrivacyReadbackPolicy.IsSpellOutAllowedInConfirmationAsync(string variableId)
        => Composition.IsSpellOutAllowedInConfirmationAsync(variableId);

    Task<string> IFormDialogPrivacyReadbackPolicy.BuildMaskedReadbackAsync(string variableId, string value, string isoCode)
        => Composition.BuildMaskedReadbackAsync(variableId, value, isoCode);
}
