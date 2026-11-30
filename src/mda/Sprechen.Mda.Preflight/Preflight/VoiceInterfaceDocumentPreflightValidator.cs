using Sprechen.Mda.Contracts.V1.VoiceInterfaces;

namespace Sprechen.Mda.Contracts.V1.Preflight;

/// <summary>
/// Prüft Referenzkennungen, Versionen, Sprachabdeckung und ausgewählte Inhalte
/// des Sprachoberflächendokuments mit seinen geladenen Katalogen.
/// </summary>
internal sealed class VoiceInterfaceDocumentPreflightValidator
{
    private readonly CatalogReferenceEqualityPreflightValidator _catalogReferenceValidator = new();
    private readonly VoiceLexiconProfileSetPreflightValidator _lexiconProfileSetValidator = new();
    private readonly VoiceInterfacePreflightValidator _voiceInterfaceValidator = new();

    public PreflightResult Validate(
        VoiceInterfaceDocument document,
        VoiceResourceCatalog resourceCatalog,
        GenericPromptCatalog promptCatalog,
        VoiceLexiconCatalog lexiconCatalog,
        WakeWordCatalog wakeWordCatalog,
        WakeWordDetectorCatalog wakeWordDetectorCatalog)
    {
        var errors = new List<PreflightIssue>();

        _voiceInterfaceValidator.ValidateSpeechOutput(errors, document.FirstPcmEnqueueTimeoutMs, document.FirstPcmTimeoutEarconId);

        ValidateDocumentContent(errors, document, resourceCatalog, promptCatalog, wakeWordCatalog, wakeWordDetectorCatalog);
        _catalogReferenceValidator.Validate(
            errors,
            new(document.ResourceCatalog.ResourceModelId, resourceCatalog.ResourceModelId,
                Path: "$.resourceCatalog.resourceModelId", Noun: "resourceModelId"),
            new(document.ResourceCatalog.CatalogVersion, resourceCatalog.CatalogVersion,
                Path: "$.resourceCatalog.catalogVersion", Noun: "resource catalog version"));
        _catalogReferenceValidator.Validate(
            errors,
            new(document.PromptCatalog.PromptCatalogModelId, promptCatalog.PromptCatalogModelId,
                Path: "$.promptCatalog.promptCatalogModelId", Noun: "promptCatalogModelId"),
            new(document.PromptCatalog.CatalogVersion, promptCatalog.CatalogVersion,
                Path: "$.promptCatalog.catalogVersion", Noun: "prompt catalog version"));
        _catalogReferenceValidator.Validate(
            errors,
            new(document.LexiconCatalog.LexiconModelId, lexiconCatalog.LexiconModelId,
                Path: "$.lexiconCatalog.lexiconModelId", Noun: "lexiconModelId"),
            new(document.LexiconCatalog.CatalogVersion, lexiconCatalog.CatalogVersion,
                Path: "$.lexiconCatalog.catalogVersion", Noun: "lexicon catalog version"));
        _lexiconProfileSetValidator.ValidateExactMatch(errors, document.SupportedLanguages, lexiconCatalog, "$.lexiconCatalog", document.LexiconCatalog.LexiconModelId);
        _catalogReferenceValidator.Validate(
            errors,
            new(document.WakeWordCatalog.WakeWordModelId, wakeWordCatalog.WakeWordModelId,
                Path: "$.wakeWordCatalog.wakeWordModelId", Noun: "wakeWordModelId"),
            new(document.WakeWordCatalog.CatalogVersion, wakeWordCatalog.CatalogVersion,
                Path: "$.wakeWordCatalog.catalogVersion", Noun: "wake-word catalog version"));
        _catalogReferenceValidator.Validate(
            errors,
            new(document.WakeWordDetectorCatalog.DetectorCatalogModelId, wakeWordDetectorCatalog.DetectorCatalogModelId,
                Path: "$.wakeWordDetectorCatalog.detectorCatalogModelId", Noun: "detectorCatalogModelId"),
            new(document.WakeWordDetectorCatalog.CatalogVersion, wakeWordDetectorCatalog.CatalogVersion,
                Path: "$.wakeWordDetectorCatalog.catalogVersion", Noun: "wake-word detector catalog version"));
        ValidateWakeWordProfileCoverage(errors, document, wakeWordCatalog);

        return new PreflightResult(errors, []);
    }

    private static void ValidateDocumentContent(
        List<PreflightIssue> errors,
        VoiceInterfaceDocument document,
        VoiceResourceCatalog resourceCatalog,
        GenericPromptCatalog promptCatalog,
        WakeWordCatalog wakeWordCatalog,
        WakeWordDetectorCatalog wakeWordDetectorCatalog)
    {
        VoiceLanguageProfilePreflightValidation.ValidateDefaultLanguage(
            errors,
            document.SupportedLanguages,
            document.DefaultLanguage,
            "$.defaultLanguage",
            document.VoiceInterfaceId);
        VoiceResourceCatalogPreflightValidation.ValidateResources(
            errors,
            document.SupportedLanguages,
            document.StrictLocalization,
            resourceCatalog.Resources,
            "$.resourceCatalog.resources");
        GenericPromptCatalogPreflightValidation.ValidatePromptCatalog(
            errors,
            document.SupportedLanguages,
            document.DefaultLanguage,
            document.StrictLocalization,
            promptCatalog,
            "$.promptCatalog.promptsByLanguage");
        WakeWordCatalogProfilePreflightValidation.ValidateCatalog(
            errors,
            document.SupportedLanguages,
            wakeWordCatalog,
            "$.wakeWordCatalog");
        WakeWordDetectorCatalogReferencePreflightValidation.ValidateDetectorTargetsWakeWordCatalog(
            errors,
            wakeWordCatalog,
            wakeWordDetectorCatalog,
            "$.wakeWordDetectorCatalog");
    }

    private static void ValidateWakeWordProfileCoverage(
        List<PreflightIssue> errors,
        VoiceInterfaceDocument document,
        WakeWordCatalog wakeWordCatalog)
    {
        VoiceLanguageProfilePreflightValidation.ValidateLanguageProfilesExactMatch(
            errors,
            document.SupportedLanguages,
            wakeWordCatalog.ActivationProfilesByLanguage.Select(profile => profile.LanguageCode).ToArray(),
            "$.wakeWordCatalog.activationProfilesByLanguage",
            document.WakeWordCatalog.WakeWordModelId,
            "wake-word profile");
    }
}
