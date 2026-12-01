using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormVoiceCommandFieldInteractionSpeechFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandRepeatHandlerTests
{
    [Theory]
    [InlineData(GlobalCommandIds.Repeat, true)]
    [InlineData(GlobalCommandIds.Next, false)]
    [InlineData(GlobalCommandIds.Back, false)]
    [InlineData(GlobalCommandIds.Help, false)]
    [InlineData(GlobalCommandIds.Status, false)]
    public void CanHandle_ClaimsOnlyRepeat(string commandId, bool expected)
    {
        var handler = new FormVoiceCommandRepeatHandler(
            Mock.Of<IFormVoiceCommandSpokenOutputReplayBuffer>(),
            Mock.Of<IFormVoiceCommandSpeechService>(),
            Mock.Of<IFormVoiceCommandPromptService>());

        Assert.Equal(expected, handler.CanHandle(CommandId.From(commandId)));
    }

    [Fact]
    public async Task HandleAsync_ReplaysLastSpokenOutputVerbatim()
    {
        const string lastOutput = "Die Eingabe ist hier nicht gueltig.";
        var replayBuffer = CreateReplayBuffer(lastOutput);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        AllowGermanFeedback(speechService, lastOutput);
        var promptService = new Mock<IFormVoiceCommandPromptService>(MockBehavior.Strict);

        var (context, result) = await HandleRepeatAsync(replayBuffer, speechService, promptService);

        Assert.Null(result);
        speechService.Verify(
            item => item.SpeakSafeAsync(
                lastOutput,
                "de",
                context.Selection.VoiceSettings,
                It.IsAny<CancellationToken>()),
            Times.Once);
        promptService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task HandleAsync_WhenNothingRecorded_ReReadsFocusedField()
    {
        var replayBuffer = CreateReplayBuffer(null);
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var promptService = new Mock<IFormVoiceCommandPromptService>(MockBehavior.Strict);
        promptService
            .Setup(item => item.SpeakHelpForFocusedFieldAsync(
                It.IsAny<IFormDialogRuntime>(),
                It.IsAny<IFormVoiceCommandDialogStateTracker>(),
                "de",
                It.IsAny<VoiceDialogSettings>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var (context, result) = await HandleRepeatAsync(replayBuffer, speechService, promptService);

        Assert.Null(result);
        // Bei leerem Wiederholungsspeicher erhält der Hilfedienst den Zustandstracker der Sitzung.
        // So bleibt gespeichert, welche Befehlshinweise für dieses Feld bereits angefordert wurden.
        promptService.Verify(
            item => item.SpeakHelpForFocusedFieldAsync(
                context.Runtime.Interpreter,
                context.Runtime.StateTracker,
                "de",
                context.Selection.VoiceSettings,
                It.IsAny<CancellationToken>()),
            Times.Once);
        speechService.VerifyNoOtherCalls();
    }

    private static Mock<IFormVoiceCommandSpokenOutputReplayBuffer> CreateReplayBuffer(string? lastOutput)
    {
        var replayBuffer = new Mock<IFormVoiceCommandSpokenOutputReplayBuffer>(MockBehavior.Strict);
        replayBuffer.SetupGet(item => item.LastSpokenOutput).Returns(lastOutput);
        return replayBuffer;
    }

    private static async Task<(FormVoiceCommandGlobalCommandContext Context, VoiceCommandDialogResult? Result)> HandleRepeatAsync(
        Mock<IFormVoiceCommandSpokenOutputReplayBuffer> replayBuffer,
        Mock<IFormVoiceCommandSpeechService> speechService,
        Mock<IFormVoiceCommandPromptService> promptService)
    {
        var handler = new FormVoiceCommandRepeatHandler(replayBuffer.Object, speechService.Object, promptService.Object);
        var context = FormVoiceCommandContextFixture.CreateGermanFormContext(
            GlobalCommandIds.Repeat,
            CreateContract(),
            new EvaluationSession("repeat-session", EvaluationChannel.Voice, "app", "form"));
        var result = await handler.HandleAsync(context, CancellationToken.None);
        return (context, result);
    }

    private static FormContract CreateContract()
    {
        return new FormContract
        {
            SchemaVersion = "1",
            ContractVersion = "1",
            ApplicationId = "app",
            FormId = FormId.From("form"),
            DisplayName = new LocalizedText { ["de"] = "Formular" },
            SupportedLanguages = ["de"],
            DefaultLanguage = "de",
            StrictLocalization = true,
        };
    }
}
