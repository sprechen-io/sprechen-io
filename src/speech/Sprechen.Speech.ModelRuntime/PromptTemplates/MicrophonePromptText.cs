using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.Speech.ModelRuntime.PromptTemplates;

/// <summary>Löst Hinweise zu Geräten, Berechtigungen und technischen Mikrofonfehlern auf.</summary>
public static class MicrophonePromptText
{
    public static string GetSessionMicrophoneUnavailableDeviceNotFoundPrompt(string isoCode, PolitenessLevel politenessLevel = PolitenessLevel.Formal)
        => DialogFlowPromptTemplates.ResolvePolitenessVariantPrompt(
            isoCode,
            FormDialogPromptIds.SessionMicrophoneUnavailableDeviceNotFound,
            politenessLevel,
            new Dictionary<string, string?>());

    public static string GetSessionMicrophoneUnavailablePermissionDeniedPrompt(string isoCode, PolitenessLevel politenessLevel = PolitenessLevel.Formal)
        => DialogFlowPromptTemplates.ResolvePolitenessVariantPrompt(
            isoCode,
            FormDialogPromptIds.SessionMicrophoneUnavailablePermissionDenied,
            politenessLevel,
            new Dictionary<string, string?>());

    public static string GetSessionMicrophoneUnavailableTechnicalPrompt(string isoCode, PolitenessLevel politenessLevel = PolitenessLevel.Formal)
        => DialogFlowPromptTemplates.ResolvePolitenessVariantPrompt(
            isoCode,
            FormDialogPromptIds.SessionMicrophoneUnavailableTechnical,
            politenessLevel,
            new Dictionary<string, string?>());
}
