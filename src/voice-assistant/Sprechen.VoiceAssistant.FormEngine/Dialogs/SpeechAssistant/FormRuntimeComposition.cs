using System.Collections.Immutable;
using Sprechen.Common.Cqrs;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Speech.DialogRuntime.Contracts.Dialogs.SpeechAssistant;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormEditing;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormFocus;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormNavigation;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormPrivacy;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormRules;
using Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant.Cqrs.FormStatus;

namespace Sprechen.VoiceAssistant.FormEngine.Dialogs.SpeechAssistant;

/// <summary>
/// Enthält Zustand, Definitionen, Dienste und Befehlsausführer eines Formularlaufs.
/// </summary>
internal sealed record FormRuntimeComposition(
    FormMutableStateStore MutableState,
    FormDialogDefinitionState DefinitionState,
    FormDialogDependencies Services,
    FormTranscriptApplicator TranscriptApplicationService,
    FormValidationErrorFocusPolicy ValidationErrorFocusService,
    FormAdditionalFieldProposalDependencies AdditionalFieldProposal,
    ICqrsFormNavigationExecutor NavigationExecutor,
    ICqrsFormRulesExecutor RulesExecutor,
    ICqrsFormEditingExecutor EditingExecutor,
    ICqrsFormFocusExecutor FocusExecutor,
    ICqrsFormPrivacyExecutor PrivacyExecutor,
    ICqrsFormStatusExecutor StatusExecutor,
    IEventStore EventStore)
{
    internal void InitializeFocusAndRules()
    {
        Services.Navigator.EnsureFocusIsValid();
        // Der Regelablauf übernimmt Wiederherstellung und Fehlerrückmeldung bei fehlender Konvergenz.
        _ = Services.RuleOrchestrationService.TryApplyRules(RuleScopes.OnInit, out _);
        Services.Navigator.EnsureFocusIsValid();
    }

    internal FormContract Contract => DefinitionState.Contract;

    internal PolitenessLevel PolitenessLevel => DefinitionState.PolitenessLevel;

    internal Task<ImmutableDictionary<string, string>> GetValuesSnapshotAsync()
        => StatusExecutor.GetValuesSnapshotAsync();

    internal Task<FormFieldSnapshot> GetFocusedFieldAsync()
        => FocusExecutor.GetFocusedFieldAsync();

    internal Task<FormDiscoverySnapshot> GetDiscoverySnapshotAsync()
        => StatusExecutor.GetDiscoverySnapshotAsync();

    internal Task<FormStatusSnapshot> GetStatusSnapshotAsync()
        => StatusExecutor.GetStatusSnapshotAsync();

    internal Task<FormDetailedStatusSnapshot> GetDetailedStatusSnapshotAsync()
        => StatusExecutor.GetDetailedStatusSnapshotAsync();

    internal Task<ImmutableArray<FormSummaryItem>> BuildSummaryItemsAsync()
        => StatusExecutor.BuildSummaryItemsAsync();

    internal Task<FormInputResult> ApplyTranscriptAsync(string transcript)
        => EditingExecutor.ApplyTranscriptAsync(transcript);

    internal Task<FormInputResult> ApplyComposedValueAsync(string composedValue)
        => EditingExecutor.ApplyComposedValueAsync(composedValue);

    internal Task<ImmutableArray<FormConstraintViolation>> ValidateAllAsync()
        => StatusExecutor.ValidateAllAsync();

    internal Task<FormConstraintViolation?> FocusNextErrorAsync()
        => NavigationExecutor.FocusNextErrorAsync();

    internal Task<FocusNextOpenRequiredFieldResult> FocusNextOpenRequiredFieldAsync()
        => NavigationExecutor.FocusNextOpenRequiredFieldAsync();

    internal Task<ImmutableArray<string>> ApplySubmitAttemptRulesAsync()
        => RulesExecutor.ApplySubmitAttemptRulesAsync();

    internal Task<ImmutableArray<string>> ApplyEnterFieldGroupRulesAsync()
        => RulesExecutor.ApplyEnterFieldGroupRulesAsync();

    internal Task<bool> SetFocusToFieldIdAsync(string fieldId)
        => FocusExecutor.SetFocusToFieldIdAsync(fieldId);

    internal Task<bool> SetFocusedFieldInputModeAsync(string inputMode)
        => FocusExecutor.SetFocusedFieldInputModeAsync(inputMode);

    internal Task<FormFieldInputModeAvailability> GetFocusedFieldInputModeAvailabilityAsync(string inputMode)
        => FocusExecutor.GetFocusedFieldInputModeAvailabilityAsync(inputMode);

    internal Task RecordDeniedFieldTurnAnnouncementAsync()
        => FocusExecutor.RecordDeniedFieldTurnAnnouncementAsync();

    internal Task<bool> HasDeniedFieldTurnAnnouncementAsync()
        => FocusExecutor.HasDeniedFieldTurnAnnouncementAsync();

    internal Task<VoiceInputAllowedResult> IsVoiceInputAllowedAsync(string variableId)
        => PrivacyExecutor.IsVoiceInputAllowedAsync(variableId);

    internal Task<VoiceInputAllowedResult> ShouldOfferSilentInputOptionAsync(string variableId)
        => PrivacyExecutor.ShouldOfferSilentInputOptionAsync(variableId);

    internal Task<bool> RequiresReadbackOptInAsync(string variableId)
        => PrivacyExecutor.RequiresReadbackOptInAsync(variableId);

    internal Task<bool> CanSpeakValueInConfirmationAsync(string variableId, bool explicitOptIn)
        => PrivacyExecutor.CanSpeakValueInConfirmationAsync(variableId, explicitOptIn);

    internal Task<bool> IsSpellOutAllowedInConfirmationAsync(string variableId)
        => PrivacyExecutor.IsSpellOutAllowedInConfirmationAsync(variableId);

    internal Task<string> BuildMaskedReadbackAsync(string variableId, string value, string isoCode)
        => PrivacyExecutor.BuildMaskedReadbackAsync(variableId, value, isoCode);
}
