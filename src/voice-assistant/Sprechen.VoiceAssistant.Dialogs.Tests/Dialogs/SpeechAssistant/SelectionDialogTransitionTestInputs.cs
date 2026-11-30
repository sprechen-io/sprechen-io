using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal static class SelectionDialogTransitionTestInputs
{
    internal static Task<SelectionDialogIntentStep<ApplicationInfo>> EvaluateCatalogTransitionAsync(
        SelectionCandidate<ApplicationInfo> selected,
        SelectionCandidateResolutionKind resolutionKind,
        ConfirmationPolicy confirmationPolicy)
        => new FormsCatalogSelectionTransitionPolicy(new SelectionConfirmationPolicyEvaluator())
            .EvaluateAsync(
                selected,
                resolutionKind,
                confirmationPolicy,
                CreatePromptContext(),
                PolitenessLevel.Formal,
                "en",
                CancellationToken.None);

    internal static Task<SelectionDialogIntentStep<FormInfo>> EvaluateFormTransitionAsync(
        SelectionCandidate<FormInfo> selected,
        SelectionCandidateResolutionKind resolutionKind,
        ConfirmationPolicy confirmationPolicy)
    {
        var context = CreateFormTransitionContext(confirmationPolicy);
        return new FormSelectionTransitionPolicy(new SelectionConfirmationPolicyEvaluator())
            .EvaluateAsync(selected, resolutionKind, context, CancellationToken.None);
    }

    internal static CatalogPromptContext CreatePromptContext(params CatalogVoicePrompt[] prompts)
    {
        var application = new ApplicationDescriptor
        {
            ApplicationId = "sample.app",
            DisplayName = new LocalizedText { ["en"] = "Sample App" },
            Description = new LocalizedText { ["en"] = "Sample App" },
            SupportedLanguages = ["en"],
            DefaultLanguage = "en",
            Forms =
            [
                new FormDescriptor
                {
                    FormId = FormId.From("form-1"),
                    DisplayName = new LocalizedText { ["en"] = "Form 1" },
                    Description = new LocalizedText { ["en"] = "Form 1" },
                    LatestContractVersion = "1",
                    AvailableContractVersions = ["1"]
                }
            ]
        };
        var catalog = new FormsCatalog
        {
            SchemaVersion = "1",
            CatalogVersion = "1",
            SelectionDialog = new ApplicationSelectionDialog
            {
                SchemaVersion = "1",
                ModelVersion = "1",
                SelectionDialogId = "default.selectionDialog",
                SupportedLanguages = ["en"],
                DefaultLanguage = "en",
                StrictLocalization = true,
                Prompts = [.. prompts]
            },
            Applications = [application]
        };

        return CatalogPromptContext.CreateForApplication(catalog, application);
    }

    internal static FormSelectionTransitionContext CreateFormTransitionContext(
        ConfirmationPolicy confirmationPolicy,
        params CatalogVoicePrompt[] prompts)
        => new(
            confirmationPolicy,
            completedFormIds: new HashSet<string>(StringComparer.OrdinalIgnoreCase),
            formNamesById: new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase),
            CreatePromptContext(prompts),
            PolitenessLevel.Formal,
            "en");

    internal static SelectionCandidate<ApplicationInfo> CreateApplicationCandidate()
    {
        var item = new ApplicationInfo("app", "Sample App", "Sample", ["tag"]);
        return SelectionCandidate<ApplicationInfo>.Create(
            item,
            item.Id,
            item.DisplayName,
            stableNumber: 3,
            SelectionRevision.Initial);
    }

    internal static SelectionCandidate<FormInfo> CreateFormCandidate()
    {
        var item = new FormInfo("form-1", "Form 1", []);
        return SelectionCandidate<FormInfo>.Create(
            item,
            item.Id,
            item.DisplayName,
            stableNumber: 4,
            SelectionRevision.Initial);
    }
}
