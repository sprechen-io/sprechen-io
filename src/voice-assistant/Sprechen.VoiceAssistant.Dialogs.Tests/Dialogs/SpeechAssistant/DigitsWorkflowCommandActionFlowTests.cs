using Moq;
using Sprechen.Mda.Contracts.V1;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class DigitsWorkflowCommandActionFlowTests
{
    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public async Task HandleAsync_WhenReadbackDigits_DoesNotMutateBuffer_AndSpeaks(string isoCode)
    {
        var (buffer, spoken) = await RunCommandAsync(DigitsWorkflowCommand.ReadbackDigits, isoCode);

        Assert.Equal("12345", buffer.GetDigits());
        Assert.Single(spoken);
        Assert.NotEqual(string.Empty, spoken[0].Trim());
    }

    [Fact]
    public async Task HandleAsync_WhenReadbackDigits_GermanReadback_NamesTheCapturedDigits()
    {
        var (buffer, spoken) = await RunCommandAsync(DigitsWorkflowCommand.ReadbackDigits, "de");

        // Der Ausgabetext trennt Ziffern durch Leerzeichen und Blöcke durch Kommas.
        // Der gespeicherte Wert bleibt ohne Trennzeichen; tatsächliche Sprechpausen werden nicht gemessen.
        Assert.Contains("1 2 3, 4 5", spoken[0]);
        Assert.Equal("12345", buffer.GetDigits());
    }

    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("fr")]
    [InlineData("es")]
    [InlineData("it")]
    public async Task HandleAsync_WhenRedictateLastBlock_RemovesLastBlock_AndAnnounces(string isoCode)
    {
        var (buffer, spoken) = await RunCommandAsync(DigitsWorkflowCommand.RedictateLastBlock, isoCode);

        Assert.Equal("123", buffer.GetDigits());
        Assert.Single(spoken);
        Assert.NotEqual(string.Empty, spoken[0].Trim());
    }

    [Fact]
    public async Task HandleAsync_WhenRedictateLastBlock_GermanPrompt_AnnouncesTheDeletion()
    {
        var (_, spoken) = await RunCommandAsync(DigitsWorkflowCommand.RedictateLastBlock, "de");

        // Der Hinweis nennt die Löschung, damit die Änderung ohne Sichtkontrolle verständlich ist.
        Assert.Contains("gelöscht", spoken[0]);
    }

    [Theory]
    [InlineData(DigitsWorkflowCommand.RemoveLastDigit, "1234")]
    [InlineData(DigitsWorkflowCommand.RemoveLastBlock, "123")]
    [InlineData(DigitsWorkflowCommand.RedictateLastBlock, "123")]
    public async Task HandleAsync_EveryDestructiveCommand_MutatesBuffer_AndSpeaks(
        DigitsWorkflowCommand command,
        string expectedDigits)
    {
        var (buffer, spoken) = await RunCommandAsync(command, "de");

        Assert.Equal(expectedDigits, buffer.GetDigits());
        Assert.Single(spoken);
    }

    private static async Task<(DigitsWorkflowBuffer Buffer, List<string> Spoken)> RunCommandAsync(
        DigitsWorkflowCommand command,
        string isoCode)
    {
        var spoken = new List<string>();
        var actionFlow = CreateActionFlow(spoken);
        var buffer = CreateBuffer("123", "45");

        await actionFlow.HandleAsync(
            command,
            buffer,
            CharacterWorkflowTestContext.Create(isoCode, wakeWordActivationForms: []),
            SpellingWorkflowTestFactory.CreateField(InputMode.Digits),
            AccumulationListeningTurnTestSetup.CreateSession(),
            CancellationToken.None);

        return (buffer, spoken);
    }

    private static DigitsWorkflowCommandActionFlow CreateActionFlow(List<string> spoken)
    {
        var speechService = CharacterWorkflowTestSpeech.CreateRecording((text, _) => spoken.Add(text));
        speechService.SetupValueCapture()
            .ReturnsCapture(
                (_, _, _, onStartListening, _, _, _, _) =>
                {
                    onStartListening();
                    return Task.FromResult<SpeechCaptureResult>(new SpeechCaptureResult("weiter", null));
                });

        return new DigitsWorkflowCommandActionFlow(
            new Mock<IEvaluationTelemetry>(MockBehavior.Loose).Object,
            speechService.Object,
            new DigitsWorkflowNoValuePrompt(speechService.Object));
    }

    private static DigitsWorkflowBuffer CreateBuffer(params string[] blocks)
    {
        var buffer = new DigitsWorkflowBuffer();
        foreach (var block in blocks)
        {
            buffer.Append(block, confidencePercent: null);
        }

        return buffer;
    }
}
