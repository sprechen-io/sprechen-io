using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandSharedVariableAnnouncementServiceTests
{
    [Fact]
    public async Task SpeakSharedVariableAnnouncementAsync_WhenNoAdoptions_DoesNotSpeak()
    {
        var calls = await SpeakAnnouncementAsync([], "de");

        Assert.Empty(calls);
    }

    [Fact]
    public async Task SpeakSharedVariableAnnouncementAsync_WhenSourceAndLabelProvided_SpeaksAnnouncement()
    {
        var calls = await SpeakAnnouncementAsync([("email", "part1")], "de");

        Assert.Single(calls);
        Assert.Equal("Ein Hinweis vorab. Ich habe E-Mail aus dem Formular Teil 1 übernommen.", calls[0].Text);
        Assert.Equal("de", calls[0].IsoCode);
    }

    [Fact]
    public async Task SpeakSharedVariableAnnouncementAsync_WhenPromptTemplateConfigured_UsesContractPrompt()
    {
        var projections = FormPromptTestContract.CreateVoiceProjections(
            (FormDialogPromptIds.SharedVariableAnnouncementSourceAndLabels,
                "MODELL: {{fieldLabels}} aus {{sourceFormName}}."));

        var calls = await SpeakAnnouncementAsync([("email", "part1")], "de", projections);

        Assert.Single(calls);
        Assert.Equal("MODELL: E-Mail aus Teil 1.", calls[0].Text);
    }

    [Fact]
    public async Task SpeakSharedVariableAnnouncementAsync_WithoutPromptTemplate_UsesLocalizedFrenchFallback()
    {
        var calls = await SpeakAnnouncementAsync([("email", "part1")], "fr");

        Assert.Single(calls);
        Assert.StartsWith("Note :", calls[0].Text, StringComparison.Ordinal);
    }

    private static async Task<IReadOnlyList<(string Text, string IsoCode, double SpeechRate)>> SpeakAnnouncementAsync(
        ImmutableArray<(string VariableId, string? SourceFormId)> adoptions,
        string isoCode,
        ContractProjections? projections = null)
    {
        var speechService = new RecordingSpeechService();
        var service = CreateService(speechService);
        var application = FormVoiceCommandContextFixture.CreateGermanApplication(
            "multi",
            "Multi",
            FormVoiceCommandContextFixture.CreateGermanForm("part1", "Teil 1"),
            FormVoiceCommandContextFixture.CreateGermanForm("part2", "Teil 2"));
        var currentForm = FormVoiceCommandContextFixture.CreateGermanForm("part2", "Teil 2");
        var contract = CreateContract(projections);

        await service.SpeakSharedVariableAnnouncementAsync(
            application,
            currentForm,
            contract,
            adoptions,
            isoCode,
            new VoiceDialogSettings(),
            CancellationToken.None);

        return speechService.Calls;
    }

    private static FormVoiceCommandSharedVariableAnnouncementService CreateService(
        IFormVoiceCommandSpeechService speechService)
        => new(
            speechService,
            new SharedVariableAnnouncementContentResolver(
                new SharedVariableAnnouncementLabelResolver(),
                new SharedVariableAnnouncementSourceResolver()),
            new SharedVariableAnnouncementPromptResolver());

    private static FormContract CreateContract(ContractProjections? projections)
        => new()
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "multi",
            FormId = FormId.From("part2"),
            DisplayName = new LocalizedText { ["de"] = "Teil 2" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true,
            Fields =
            [
                GermanFormTestBuilder.CreateField("email", "email", "E-Mail")
            ],
            Projections = projections
        };
}
