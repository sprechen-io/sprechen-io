using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.CatalogPromptModelFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionConfirmationProviderFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft den erzeugten Bestätigungstext für jeden SelectionConfirmationPromptKind
/// anhand ausdrücklich festgelegter Erwartungen. Neue Enumwerte benötigen
/// einen eigenen Erwartungswert; die Standardverzweigung lehnt sie ab.
/// </summary>
public sealed class FormSelectionRuntimePromptProvidersFactoryTests
{
    public static TheoryData<SelectionConfirmationPromptKind> EveryKind => CreateConfirmationKinds();

    [Theory]
    [MemberData(nameof(EveryKind))]
    public async Task ConfirmationPrompt_ResolvesTheModeledFormIdForEveryKind(SelectionConfirmationPromptKind kind)
    {
        var promptContext = CreateConfirmationPromptContext(FormSelectionPromptBuilder.CommonIntentPromptIds);
        var session = CreateSession(promptContext);
        var selected = CreateCandidate("alpha", "Alpha", 3);
        var retained = SelectionCandidateSnapshot<FormInfo>.Create(
            SelectionRevision.Initial,
            [selected, CreateCandidate("beta", "Beta", 5)]);
        var activeStagePrompt = SelectionDialogPrompt.FromText("active stage");
        var request = new SelectionConfirmationPromptRequest<FormInfo>(
            kind,
            selected,
            retained,
            SelectionConfirmationCaptureStage.ExplicitAuthorization,
            activeStagePrompt);

        var providers = new FormSelectionRuntimePromptProvidersFactory().Create(session);
        var prompt = await providers.GetConfirmationPromptAsync(request, CancellationToken.None);

        Assert.Equal(ExpectedText(kind, "catalog.form", CatalogDialogPromptIds.FormConfirmationRepeat), prompt.Text);
    }

    [Theory]
    [InlineData(SelectionConfirmationCaptureStage.Initial, "id=catalog.form.confirmation.help.initial name=Alpha number={{number}}")]
    [InlineData(SelectionConfirmationCaptureStage.ExplicitAuthorization, "id=catalog.form.confirmation.help.explicitAuthorization name=Alpha number=3")]
    [InlineData(SelectionConfirmationCaptureStage.ConfidenceFaultRetry, "id=catalog.form.confirmation.help.confidenceFaultRetry name=Alpha number=3")]
    public async Task ContextualHelp_ResolvesTheStageSpecificFormId(
        SelectionConfirmationCaptureStage stage,
        string expectedText)
    {
        var promptContext = CreateConfirmationPromptContext(FormSelectionPromptBuilder.CommonIntentPromptIds);
        var session = CreateSession(promptContext);
        var selected = CreateCandidate("alpha", "Alpha", 3);
        var retained = SelectionCandidateSnapshot<FormInfo>.Create(SelectionRevision.Initial, [selected]);
        var request = new SelectionConfirmationPromptRequest<FormInfo>(
            SelectionConfirmationPromptKind.ContextualHelp,
            selected,
            retained,
            stage,
            activeStagePrompt: null);

        var providers = new FormSelectionRuntimePromptProvidersFactory().Create(session);
        var prompt = await providers.GetConfirmationPromptAsync(request, CancellationToken.None);

        Assert.Equal(expectedText, prompt.Text);
    }

    private static FormSelectionDialogSession CreateSession(CatalogPromptContext promptContext)
        => new(
            promptContext.Catalog,
            [],
            CreatePromptRuntime(promptContext),
            new FormSelectionTransitionContext(
                ConfirmationPolicy.Always,
                new HashSet<string>(StringComparer.Ordinal),
                new Dictionary<string, string>(StringComparer.Ordinal),
                promptContext,
                PolitenessLevel.Formal,
                "en"));

    private static SelectionCandidate<FormInfo> CreateCandidate(
        string identifier,
        string displayName,
        int stableNumber)
    {
        var form = new FormInfo(identifier, displayName, []);
        return SelectionCandidate<FormInfo>.Create(
            form,
            identifier,
            displayName,
            stableNumber,
            SelectionRevision.Initial);
    }
}
