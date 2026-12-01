using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

internal sealed class FormClosingReviewFixture
{
    internal FormClosingReviewFixture(IEnumerable<string?> transcripts)
    {
        Capture = new FormClosingReviewCapture(transcripts);
        Flow = new FormClosingReviewTurnFlow(Capture.Speech.Object, Commands.CreateExecutionService());
    }

    internal FormClosingReviewCapture Capture { get; }

    internal FormClosingReviewCommands Commands { get; } = new();

    internal FormClosingReviewTurnFlow Flow { get; }

    internal static FormClosingReviewFixture ForExplicitSubmit(IEnumerable<string?> transcripts)
    {
        var review = new FormClosingReviewFixture(transcripts);
        review.Commands.RouteSubmitAsSubmitted();
        return review;
    }

    internal static FormClosingReviewTurnFlow CreateNoopClosingFlow()
        => new(
            new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Loose).Object,
            new FormVoiceCommandGlobalCommandExecutionService(
                Mock.Of<IEvaluationCommandTelemetry>(),
                Mock.Of<IFormVoiceCommandGlobalCommandRouter>()));

    internal static FormVoiceCommandContext CreateContext(string isoCode, VoiceDialogSettings voiceSettings)
    {
        var contract = new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("current"),
            DisplayName = new LocalizedText { [isoCode] = "Teil 1" },
            SupportedLanguages = [isoCode],
            DefaultLanguage = isoCode,
            StrictLocalization = true,
            EntryFieldGroupId = FieldGroupId.From("main"),
            Variables = [],
            Fields = [],
            FieldGroups = []
        };

        return NameFieldFormTestFixture.CreateContext(contract, voiceSettings, [], isoCode: isoCode);
    }
}
