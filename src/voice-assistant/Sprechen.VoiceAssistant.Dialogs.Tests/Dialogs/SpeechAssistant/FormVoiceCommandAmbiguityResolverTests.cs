using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormVoiceCommandAmbiguityResolverTests
{
    // Prüft, dass die gezeigten Eingaben keine zusätzliche Rückfrage zur
    // Unterscheidung von Befehl und Feldwert auslösen sollen. Der Resolver
    // liefert dafür None. Die weitere Befehlsausführung wird hier nicht geprüft.

    [Fact]
    public async Task ResolveAsync_WhenNoParsedCommand_ReturnsNone()
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var resolver = new FormVoiceCommandAmbiguityResolver();
        var turn = new FormVoiceCommandAmbiguityResolverTurn();

        var result = await turn.ResolveAsync(
            resolver,
            CreateInterpretation(
                hasParsedCommand: false,
                parsedCommandId: GlobalCommandIds.Next,
                isTextField: true,
                hasExplicitCommandPrefix: false,
                transcript: "weiter bitte"),
            CancellationToken.None);

        AssertNone(result);
        speechService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ResolveAsync_WhenNotTextField_ReturnsNone()
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var resolver = new FormVoiceCommandAmbiguityResolver();
        var turn = new FormVoiceCommandAmbiguityResolverTurn();

        var result = await turn.ResolveAsync(
            resolver,
            CreateInterpretation(
                hasParsedCommand: true,
                parsedCommandId: GlobalCommandIds.Next,
                isTextField: false,
                hasExplicitCommandPrefix: false,
                transcript: "weiter bitte"),
            CancellationToken.None);

        AssertNone(result);
        speechService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ResolveAsync_WhenHasExplicitCommandPrefix_ReturnsNone()
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var resolver = new FormVoiceCommandAmbiguityResolver();
        var turn = new FormVoiceCommandAmbiguityResolverTurn();

        var result = await turn.ResolveAsync(
            resolver,
            CreateInterpretation(
                hasParsedCommand: true,
                parsedCommandId: GlobalCommandIds.Next,
                isTextField: true,
                hasExplicitCommandPrefix: true,
                transcript: "kommando weiter"),
            CancellationToken.None);

        AssertNone(result);
        speechService.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(GlobalCommandIds.Cancel)]
    [InlineData(GlobalCommandIds.BackToFormSelection)]
    [InlineData(GlobalCommandIds.BackToAppSelection)]
    [InlineData(GlobalCommandIds.OpenApplications)]
    public async Task ResolveAsync_WhenAlwaysGlobalCommandWithoutAnchor_ReturnsNone(string commandId)
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var resolver = new FormVoiceCommandAmbiguityResolver();
        var turn = new FormVoiceCommandAmbiguityResolverTurn();

        var result = await turn.ResolveAsync(
            resolver,
            CreateInterpretation(
                hasParsedCommand: true,
                parsedCommandId: commandId,
                isTextField: true,
                hasExplicitCommandPrefix: false,
                transcript: "abbrechen"),
            CancellationToken.None);

        AssertNone(result);
        speechService.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(GlobalCommandIds.Next, "weiter")]
    [InlineData(GlobalCommandIds.Help, "hilfe")]
    [InlineData(GlobalCommandIds.Cancel, "abbrechen")]
    [InlineData(GlobalCommandIds.Cancel, "ich moechte das hier abbrechen und neu")]
    [InlineData(GlobalCommandIds.Repeat, "wiederholen")]
    [InlineData(GlobalCommandIds.Repeat, "meine adresse ist wiederholen strasse 1")]
    [InlineData(GlobalCommandIds.ChangeLanguage, "auf englisch wechseln")]
    [InlineData(GlobalCommandIds.ChangePoliteness, "sei locker")]
    public async Task ResolveAsync_ForFreeTextCommandCandidate_ReturnsNoneWithoutAskingRueckfrage(
        string parsedCommandId,
        string transcript)
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var resolver = new FormVoiceCommandAmbiguityResolver();
        var turn = new FormVoiceCommandAmbiguityResolverTurn();

        var result = await turn.ResolveAsync(
            resolver,
            CreateInterpretation(
                hasParsedCommand: true,
                parsedCommandId: parsedCommandId,
                isTextField: true,
                hasExplicitCommandPrefix: false,
                transcript: transcript),
            CancellationToken.None);

        AssertNone(result);
        speechService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ResolveAsync_WhenOkayLeadIn_ReturnsNone()
    {
        var speechService = new Mock<IFormVoiceCommandSpeechService>(MockBehavior.Strict);
        var resolver = new FormVoiceCommandAmbiguityResolver();
        var turn = new FormVoiceCommandAmbiguityResolverTurn();

        var result = await turn.ResolveAsync(
            resolver,
            CreateInterpretation(
                hasParsedCommand: true,
                parsedCommandId: GlobalCommandIds.Next,
                isTextField: true,
                hasExplicitCommandPrefix: false,
                transcript: "okay weiter"),
            CancellationToken.None);

        AssertNone(result);
        speechService.VerifyNoOtherCalls();
    }

    private static void AssertNone(AmbiguityResolutionResult result)
    {
        var none = AmbiguityResolutionResult.None();
        Assert.Equal(none.ExecuteCommand, result.ExecuteCommand);
        Assert.Equal(none.EmitAcceptedTelemetry, result.EmitAcceptedTelemetry);
        Assert.Equal(none.ResolutionStrategy, result.ResolutionStrategy);
    }

    // Ein unerwartet aktiviertes Mehrdeutigkeitssignal muss einen Fehler melden,
    // solange die zugehörige Rückfrage nicht bereitsteht.
    [Fact]
    public async Task ResolveAsync_WhenASignalFires_ThrowsBecauseNoClarificationDialogExists()
    {
        var resolver = new FormVoiceCommandAmbiguityResolver(new FiringAmbiguitySignalTestDouble());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => new FormVoiceCommandAmbiguityResolverTurn().ResolveAsync(
            resolver,
            CreateInterpretation(
                hasParsedCommand: true,
                parsedCommandId: GlobalCommandIds.Next,
                isTextField: true,
                hasExplicitCommandPrefix: false,
                transcript: "weiter"),
            CancellationToken.None));
        Assert.Contains("no clarification dialog", exception.Message, StringComparison.Ordinal);
    }

    private static FormVoiceCommandTranscriptInterpretation CreateInterpretation(
        bool hasParsedCommand,
        string parsedCommandId,
        bool isTextField,
        bool hasExplicitCommandPrefix,
        string transcript)
        => new(
            new FormVoiceCommandTranscriptSource(transcript, transcript, hasExplicitCommandPrefix),
            new FormVoiceCommandParsedCommand(
                hasParsedCommand,
                parsedCommandId,
                ParsedCommandArgument: null,
                CommandSignalClass.NoCommand),
            new FormVoiceCommandInterpretationMode(
                isTextField,
                IsLiteralMode: false,
                IsDigitsMode: false,
                ShouldExecuteParsedCommand: false,
                ShouldExecuteParsedCommandInDigitsMode: false));
}
