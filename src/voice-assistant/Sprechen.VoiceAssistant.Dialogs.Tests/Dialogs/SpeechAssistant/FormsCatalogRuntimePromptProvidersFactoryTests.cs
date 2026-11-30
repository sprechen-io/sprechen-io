using Sprechen.Mda.Contracts.V1.Catalog;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.CatalogPromptModelFixture;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.SelectionConfirmationProviderFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft die Zuordnung der Bestätigungsarten zu den modellierten Anwendungstexten.
/// </summary>
public sealed class FormsCatalogRuntimePromptProvidersFactoryTests
{
    public static TheoryData<SelectionConfirmationPromptKind> EveryKind => CreateConfirmationKinds();

    [Theory]
    [MemberData(nameof(EveryKind))]
    public async Task ConfirmationPrompt_ResolvesTheModeledApplicationIdForEveryKind(SelectionConfirmationPromptKind kind)
    {
        var promptContext = CreateConfirmationPromptContext(FormsCatalogPromptBuilder.CommonIntentPromptIds);
        var session = CreateSession(promptContext);
        var selected = CreateCandidate("alpha", "Alpha", 3);
        var retained = SelectionCandidateSnapshot<ApplicationInfo>.Create(
            SelectionRevision.Initial,
            [selected, CreateCandidate("beta", "Beta", 5)]);
        var activeStagePrompt = SelectionDialogPrompt.FromText("active stage");
        var request = new SelectionConfirmationPromptRequest<ApplicationInfo>(
            kind,
            selected,
            retained,
            SelectionConfirmationCaptureStage.ExplicitAuthorization,
            activeStagePrompt);

        var providers = new FormsCatalogRuntimePromptProvidersFactory().Create(session);
        var prompt = await providers.GetConfirmationPromptAsync(request, CancellationToken.None);

        Assert.Equal(ExpectedText(kind, "catalog.app", CatalogDialogPromptIds.AppConfirmationRepeat), prompt.Text);
    }

    [Theory]
    [InlineData(SelectionConfirmationCaptureStage.Initial, "id=catalog.app.confirmation.help.initial name=Alpha number={{number}}")]
    [InlineData(SelectionConfirmationCaptureStage.ExplicitAuthorization, "id=catalog.app.confirmation.help.explicitAuthorization name=Alpha number=3")]
    [InlineData(SelectionConfirmationCaptureStage.ConfidenceFaultRetry, "id=catalog.app.confirmation.help.confidenceFaultRetry name=Alpha number=3")]
    public async Task ContextualHelp_ResolvesTheStageSpecificApplicationId(
        SelectionConfirmationCaptureStage stage,
        string expectedText)
    {
        var promptContext = CreateConfirmationPromptContext(FormsCatalogPromptBuilder.CommonIntentPromptIds);
        var session = CreateSession(promptContext);
        var selected = CreateCandidate("alpha", "Alpha", 3);
        var retained = SelectionCandidateSnapshot<ApplicationInfo>.Create(SelectionRevision.Initial, [selected]);
        var request = new SelectionConfirmationPromptRequest<ApplicationInfo>(
            SelectionConfirmationPromptKind.ContextualHelp,
            selected,
            retained,
            stage,
            activeStagePrompt: null);

        var providers = new FormsCatalogRuntimePromptProvidersFactory().Create(session);
        var prompt = await providers.GetConfirmationPromptAsync(request, CancellationToken.None);

        Assert.Equal(expectedText, prompt.Text);
    }

    private static FormsCatalogDialogSession CreateSession(CatalogPromptContext promptContext)
        => new(
            promptContext.Catalog,
            [],
            promptContext,
            CreatePromptRuntime(promptContext),
            ConfirmationPolicy.Always);

    private static SelectionCandidate<ApplicationInfo> CreateCandidate(
        string identifier,
        string displayName,
        int stableNumber)
    {
        var application = new ApplicationInfo(identifier, displayName, "desc", []);
        return SelectionCandidate<ApplicationInfo>.Create(
            application,
            identifier,
            displayName,
            stableNumber,
            SelectionRevision.Initial);
    }
}
