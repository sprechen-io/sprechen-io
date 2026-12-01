using Moq;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft Pufferänderungen, Abschlussentscheidung und angeforderte Texte
/// für Korrektur-, Abschluss- und Vorlesebefehle beim Buchstabieren.
/// </summary>
public sealed class SpellingWorkflowCommandActionFlowTests
{
    [Fact]
    public async Task HandleAsync_Complete_NonEmptyBuffer_Finalizes()
    {
        var buffer = CreateBuffer("ab", "c");

        var (outcome, spoken) = await HandleCommandAsync(SpellingWorkflowCommand.Complete, buffer, spellOutAllowed: true);

        Assert.True(outcome.Finalized);
        Assert.Empty(spoken);
    }

    [Fact]
    public async Task HandleAsync_Complete_EmptyBuffer_SpeaksNoValue_AndWaits()
    {
        var buffer = new SpellingWorkflowBuffer();

        var (outcome, spoken) = await HandleCommandAsync(SpellingWorkflowCommand.Complete, buffer, spellOutAllowed: true);

        Assert.False(outcome.Finalized);
        Assert.Single(spoken);
    }

    [Theory]
    [InlineData(SpellingWorkflowCommand.RemoveLastCharacter, "a")]
    [InlineData(SpellingWorkflowCommand.RemoveLastBlock, "a")]
    [InlineData(SpellingWorkflowCommand.ClearBuffer, "")]
    public async Task HandleAsync_EditCommand_MutatesBuffer_AndSpeaks(SpellingWorkflowCommand command, string expected)
    {
        var buffer = CreateBuffer("a", "b");

        var (outcome, spoken) = await HandleCommandAsync(command, buffer, spellOutAllowed: true);

        Assert.False(outcome.Finalized);
        Assert.Equal(expected, buffer.GetValue());
        Assert.Single(spoken);
        Assert.NotEqual(string.Empty, spoken[0].Trim());
    }

    [Fact]
    public async Task HandleAsync_EditCommand_EmptyBuffer_SpeaksNoValue()
    {
        var buffer = new SpellingWorkflowBuffer();

        var (_, spoken) = await HandleCommandAsync(SpellingWorkflowCommand.RemoveLastBlock, buffer, spellOutAllowed: true);

        Assert.Equal(string.Empty, buffer.GetValue());
        Assert.Single(spoken);
    }

    [Fact]
    public async Task HandleAsync_ReadbackCharacters_NonEmpty_SpeaksReadback_DoesNotMutate()
    {
        var buffer = CreateBuffer("ab", "c");

        var (_, spoken) = await HandleCommandAsync(SpellingWorkflowCommand.ReadbackCharacters, buffer, spellOutAllowed: true);

        Assert.Equal("abc", buffer.GetValue());
        Assert.Single(spoken);
        Assert.Contains("PHON[abc]", spoken[0], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(SpellingWorkflowCommandIds.Readback, false)]
    [InlineData(GlobalCommandIds.Repeat, true)]
    public async Task HandleAsync_ReadbackCharacters_WhenProtectedFromLocalOrGlobalCommand_SpeaksGuidanceAndWaits(
        string commandId,
        bool isGlobal)
    {
        var buffer = CreateBuffer("ab", "c");
        SpellingWorkflowCommand command;
        var mapped = isGlobal
            ? new SpellingWorkflowGlobalCommandMapper().TryMap(commandId, out command)
            : new SpellingWorkflowLocalCommandMapper().TryMap(commandId, out command);

        var (outcome, spoken) = await HandleCommandAsync(command, buffer, spellOutAllowed: false);

        Assert.True(mapped);
        Assert.False(outcome.Finalized);
        Assert.Equal("abc", buffer.GetValue());
        Assert.Equal(
            "Aus Datenschutzgr\u00fcnden kann ich diesen Wert nicht vorlesen. Sagen Sie die n\u00e4chsten Buchstaben, oder fertig.",
            Assert.Single(spoken));
    }

    [Fact]
    public async Task HandleAsync_ReadbackCharacters_EmptyBuffer_SpeaksNoValue()
    {
        var buffer = new SpellingWorkflowBuffer();

        var (_, spoken) = await HandleCommandAsync(SpellingWorkflowCommand.ReadbackCharacters, buffer, spellOutAllowed: true);

        Assert.Single(spoken);
        Assert.DoesNotContain("PHON[", spoken[0], StringComparison.Ordinal);
    }

    private static SpellingWorkflowCommandActionFlow CreateActionFlow(List<string> spoken)
    {
        var speech = CharacterWorkflowTestSpeech.CreateRecording((text, _) => spoken.Add(text)).Object;
        return new SpellingWorkflowCommandActionFlow(
            new Mock<IEvaluationFormTelemetry>(MockBehavior.Loose).Object,
            speech,
            new SpellingWorkflowNoValuePrompt(speech));
    }

    private static async Task<(CharacterAccumulationTurnOutcome Outcome, List<string> Spoken)> HandleCommandAsync(
        SpellingWorkflowCommand command,
        SpellingWorkflowBuffer buffer,
        bool spellOutAllowed)
    {
        var spoken = new List<string>();
        var flow = CreateActionFlow(spoken);
        var readback = SpellingWorkflowTestFactory.CreateBlockReadback(
            CharacterWorkflowTestSpeech.CreateRecording((text, _) => spoken.Add(text)),
            spellOutAllowed,
            (value, _) => $"PHON[{value}]");
        var outcome = await flow.HandleAsync(
            command,
            buffer,
            readback,
            SpellingWorkflowTestFactory.CreateContext("de"),
            SpellingWorkflowTestFactory.CreateField(),
            AccumulationListeningTurnTestSetup.CreateSession(),
            CancellationToken.None);
        return (outcome, spoken);
    }

    private static SpellingWorkflowBuffer CreateBuffer(params string[] blocks)
    {
        var buffer = new SpellingWorkflowBuffer();
        foreach (var block in blocks)
        {
            buffer.Append(block, confidencePercent: null);
        }

        return buffer;
    }
}
