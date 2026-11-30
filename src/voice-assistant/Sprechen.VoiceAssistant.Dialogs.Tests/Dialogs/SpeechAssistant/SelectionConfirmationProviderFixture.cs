using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class SelectionConfirmationProviderFixture
{
    internal static TheoryData<SelectionConfirmationPromptKind> CreateConfirmationKinds()
    {
        var data = new TheoryData<SelectionConfirmationPromptKind>();
        foreach (var kind in Enum.GetValues<SelectionConfirmationPromptKind>())
        {
            data.Add(kind);
        }

        return data;
    }

    internal static FormsCatalogDialogPromptRuntime CreatePromptRuntime(CatalogPromptContext promptContext)
        => new(
            promptContext,
            new SelectionDialogInteractionSettings(1.0, 0, AllowBargeIn: true, 85, 65),
            PolitenessLevel.Formal,
            "en",
            noInputTimeoutMs: 0,
            maxRetries: 0);

    internal static string ExpectedText(SelectionConfirmationPromptKind kind, string prefix, string repeatPromptId)
        => kind switch
        {
            SelectionConfirmationPromptKind.InitialConfirmation => $"id={prefix}.confirmation name=Alpha",
            SelectionConfirmationPromptKind.LowConfidenceConfirmation => $"id={prefix}.lowConfidence.confirm name=Alpha",
            SelectionConfirmationPromptKind.ExplicitAuthorization =>
                $"id={prefix}.confirmation.explicitAuthorization name=Alpha number=3",
            SelectionConfirmationPromptKind.VerificationUnavailable =>
                $"id={prefix}.confirmation.verificationUnavailable name=Alpha number=3",
            SelectionConfirmationPromptKind.NotOpenedReselect => $"id={prefix}.confirmation.notOpenedReselect name=Alpha",
            SelectionConfirmationPromptKind.Cancellation => $"id={prefix}.cancelled",
            SelectionConfirmationPromptKind.ActiveStage => "active stage",
            SelectionConfirmationPromptKind.ActiveStageList =>
                $"id={prefix}.list.intro count=2 " +
                $"id={prefix}.list.item number=3 name=Alpha " +
                $"id={prefix}.list.item number=5 name=Beta " +
                "active stage",
            SelectionConfirmationPromptKind.VerificationFailedTerminal =>
                $"id={prefix}.confirmation.verificationFailedTerminal name=Alpha",
            SelectionConfirmationPromptKind.RepairExhaustedTerminal =>
                $"id={prefix}.confirmation.repairExhaustedTerminal name=Alpha",
            SelectionConfirmationPromptKind.ContextualHelp =>
                $"id={prefix}.confirmation.help.explicitAuthorization name=Alpha number=3",
            SelectionConfirmationPromptKind.NoInputReminder => "id=" + repeatPromptId,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Every kind needs an expectation.")
        };
}
