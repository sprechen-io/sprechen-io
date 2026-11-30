using System.Text.Json;
using Sprechen.Mda.Contracts.V1.Catalog;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.ParsedCommandBranchTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class ParsedCommandBranchDecisionResolverTests
{
    private readonly ParsedCommandBranchDecisionResolver _resolver = new();
    private readonly FormVoiceCommandParsedCommandFailureDecisionResolver _failureResolver = new();
    private readonly FormVoiceCommandParsedCommandExecutionDecisionResolver _executionResolver = new();

    // Im Wörtlich-Modus behandelt der übergeordnete Ablauf gewöhnliche Befehlswörter
    // als Werte. Ohne Ausführungsfreigabe ergibt sich hier deshalb kein Befehlszweig.
    [Fact]
    public void Resolve_WhenLiteralModeNonOffCommand_ReturnsNone()
    {
        var decision = _resolver.Resolve(
            CreateContext(),
            CreateNextInterpretation(
                isLiteralMode: true,
                shouldExecuteParsedCommand: false,
                transcript: GlobalCommandIds.Next));

        Assert.Equal(ParsedCommandBranchKind.None, decision.Kind);
    }

    [Fact]
    public void Resolve_WhenExplicitCommandIsUnknown_ReturnsPromptedFailure()
    {
        var decision = _resolver.Resolve(
            CreateContext(),
            CreateNoCommandInterpretation("unbekannt", hasExplicitCommandPrefix: true));

        Assert.Equal(ParsedCommandBranchKind.PromptedFailure, decision.Kind);
        Assert.Equal(FormVoiceCommandFieldErrorCodes.UnknownCommand, decision.IssueCode);
    }

    [Fact]
    public void Resolve_WhenEditValueCommandIsParsed_ReturnsManualCorrection()
    {
        var decision = _resolver.Resolve(
            CreateContext(),
            CreateClearCommandInterpretation(
                GlobalCommandIds.EditValue,
                transcript: GlobalCommandIds.EditValue,
                shouldExecuteParsedCommand: false));

        Assert.Equal(ParsedCommandBranchKind.ManualCorrection, decision.Kind);
    }

    [Fact]
    public void Resolve_WhenParsedCommandShouldExecute_ReturnsExecuteCommand()
    {
        var decision = _resolver.Resolve(
            CreateContext(),
            CreateNextInterpretation(
                isLiteralMode: false,
                shouldExecuteParsedCommand: true,
                transcript: GlobalCommandIds.Next));

        Assert.Equal(ParsedCommandBranchKind.Execution, decision.Kind);
    }

    [Fact]
    public void Resolve_WhenNoParsedCommandAndNoExplicitCommandPrefix_ReturnsNone()
    {
        var decision = _resolver.Resolve(
            CreateContext(),
            CreateNoCommandInterpretation("unbekannt", hasExplicitCommandPrefix: false));

        Assert.Equal(ParsedCommandBranchKind.None, decision.Kind);
    }

    // Ein gewöhnliches Befehlswort im Wörtlich-Modus begründet hier keinen Fehler;
    // die Wertbehandlung liegt im übergeordneten Ablauf.
    [Fact]
    public void TryResolveFailure_WhenLiteralModeNonOffCommand_ResolvesNoFailure()
    {
        var resolved = _failureResolver.TryResolve(
            CreateContext(),
            CreateNextInterpretation(
                isLiteralMode: true,
                shouldExecuteParsedCommand: false,
                transcript: GlobalCommandIds.Next),
            out var decision);

        Assert.False(resolved);
        Assert.Equal(ParsedCommandBranchKind.None, decision.Kind);
    }

    [Fact]
    public void ResolveExecution_WhenEditValueCommandIsParsed_ReturnsManualCorrection()
    {
        var decision = _executionResolver.Resolve(
            CreateClearCommandInterpretation(
                GlobalCommandIds.EditValue,
                transcript: GlobalCommandIds.EditValue,
                shouldExecuteParsedCommand: false));

        Assert.Equal(ParsedCommandBranchKind.ManualCorrection, decision.Kind);
    }

    [Fact]
    public void ResolveExecution_WhenEditValueOnNonTextFieldSuppressedByOptionMatch_ReturnsNone()
    {
        var decision = _executionResolver.Resolve(
            CreateClearCommandInterpretation(
                GlobalCommandIds.EditValue,
                transcript: GlobalCommandIds.EditValue,
                shouldExecuteParsedCommand: false,
                isTextField: false));

        Assert.Equal(ParsedCommandBranchKind.None, decision.Kind);
    }

    [Fact]
    public void ResolveExecution_WhenEditValueOnNonTextFieldWithoutOptionMatch_ReturnsManualCorrection()
    {
        var decision = _executionResolver.Resolve(
            CreateClearCommandInterpretation(
                GlobalCommandIds.EditValue,
                transcript: GlobalCommandIds.EditValue,
                shouldExecuteParsedCommand: true,
                isTextField: false));

        Assert.Equal(ParsedCommandBranchKind.ManualCorrection, decision.Kind);
    }

    private static FormVoiceCommandContext CreateContext()
    {
        var contract = CreateGermanCommandContract();
        contract.EntryFieldGroupId = FieldGroupId.From("main");
        contract.Variables =
        [
            GermanFormTestBuilder.CreateVariable(
                VariableId.From("name"), "name", JsonDocument.Parse("""{"kind":"string"}""").RootElement)
        ];
        contract.Fields =
        [
            GermanFormTestBuilder.CreateField("name", "name", "Name", FieldEditability.UserEditable)
        ];
        contract.FieldGroups = [GermanFormTestBuilder.CreateGroup("main", "Main", "name")];

        return NameFieldFormTestFixture.CreateContext(
            contract,
            new VoiceDialogSettings(),
            sharedAdoptions: [],
            formDisplayName: "Formular",
            includeCatalogDescriptions: false);
    }
}
