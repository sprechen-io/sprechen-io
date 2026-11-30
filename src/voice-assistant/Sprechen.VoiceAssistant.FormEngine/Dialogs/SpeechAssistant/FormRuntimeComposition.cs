using Sprechen.Common.Cqrs;
using Sprechen.Mda.Contracts.V1.FormContracts;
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
}
