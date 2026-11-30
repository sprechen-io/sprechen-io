using Moq;
using Sprechen.Mda.Contracts.V1.Identifiers;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormReadOnlyFieldNavigationFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormReadOnlyFieldNavigationTestCollection.Name)]
public sealed class FormReadOnlyFieldGroupNavigationTests
{
    [Fact]
    public async Task NextBackAndFocusRepair_NeverRestOnReadOnlyField()
    {
        var interpreter = CreateInterpreter(CreateInstructionContract());
        IFormDialogRuntime runtime = interpreter;

        // Der erste Eingabefokus liegt auf einem bearbeitbaren Feld.
        Assert.Equal("refField", (await runtime.GetFocusedFieldAsync()).FieldId);

        // Vorwärtsnavigation überspringt das schreibgeschützte Hinweisfeld.
        Assert.True(await runtime.TryMoveFocusNextAsync());
        Assert.Equal("cityField", (await runtime.GetFocusedFieldAsync()).FieldId);

        // Rückwärtsnavigation überspringt das Hinweisfeld ebenfalls.
        Assert.True(await runtime.TryMoveFocusBackAsync());
        Assert.Equal("refField", (await runtime.GetFocusedFieldAsync()).FieldId);

        // Ein absichtlich ungültig gesetzter Fokus auf dem Hinweisfeld wird
        // auf ein bearbeitbares Feld verschoben.
        interpreter.MutableState.SetFocusedField(FieldId.From("instructionField"));
        interpreter.Services.Navigator.EnsureFocusIsValid();
        Assert.Equal("cityField", (await runtime.GetFocusedFieldAsync()).FieldId);
    }

    [Fact]
    public async Task TryJumpToAsync_PortOutcomes_AllThreeKindsObservableThroughTheRuntimeContract()
    {
        IFormDialogRuntime runtime = CreateInterpreter(CreateInstructionContract());

        var notFound = await runtime.TryJumpToAsync("gibt es nicht");
        Assert.Equal(FormJumpToResultKind.NotFound, notFound.Kind);
        Assert.Empty(notFound.Readbacks);

        // Das Hinweisfeld liefert den für das Vorlesen freigegebenen Wert.
        var spoken = await runtime.TryJumpToAsync("Hinweis");
        Assert.Equal(FormJumpToResultKind.SpokenReadOnlyTarget, spoken.Kind);
        var readback = Assert.Single(spoken.Readbacks);
        Assert.Equal("Hinweis", readback.Label);
        Assert.Equal(InstructionText, readback.SpokenValue);
        Assert.Equal(FormSpokenValueProjectionStatus.FullValue, readback.Status);
        Assert.Equal("refField", (await runtime.GetFocusedFieldAsync()).FieldId);

        // Ein Eingabeziel verschiebt den Fokus ohne Vorleseinhalte.
        var focused = await runtime.TryJumpToAsync("Stadt");
        Assert.Equal(FormJumpToResultKind.Focused, focused.Kind);
        Assert.Empty(focused.Readbacks);
        Assert.Equal("cityField", (await runtime.GetFocusedFieldAsync()).FieldId);
    }

    [Fact]
    public async Task JumpToReadOnlyOnlyGroup_SpeaksGroupIntroAndValuedContent_AsSuccess()
    {
        // Für die Hinweisgruppe werden Gruppentitel und vorhandener Inhalt zur Ausgabe
        // übergeben. Das leere Feld wird übersprungen; Fokus und Fehlertelemetrie bleiben unverändert.
        var jump = new FormReadOnlyFieldJumpFixture();
        IFormDialogRuntime interpreter = CreateInterpreter(CreateReadOnlyGroupContract());
        var context = FormReadOnlyFieldJumpFixture.CreateContext(interpreter, argument: "Hinweise");

        Assert.Equal("refField", (await interpreter.GetFocusedFieldAsync()).FieldId);

        await jump.HandleAsync(context);

        Assert.Equal("refField", (await interpreter.GetFocusedFieldAsync()).FieldId);
        jump.Telemetry.Verify(
            t => t.TrackNavigationError(It.IsAny<EvaluationSession>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
        Assert.Equal(2, jump.Speech.Calls.Count);
        Assert.Equal("Feldgruppe Hinweise.", jump.Speech.Calls[0].Text);
        Assert.Equal($"Hinweis ist {InstructionText}", jump.Speech.Calls[1].Text);
    }

    [Fact]
    public async Task PositionAndProgressTotals_CountOnlyAnswerableFields()
    {
        // Schreibgeschützte Hinweise sind keine bearbeitbaren Schritte und erhöhen deshalb
        // nicht die Gesamtzahl der Eingabefelder im Fortschritt.
        IFormDialogRuntime interpreter = CreateInterpreter(CreateInstructionContract());

        var statusSnapshot = await interpreter.GetStatusSnapshotAsync();

        // refField und cityField sind bearbeitbar, instructionField ist nur sichtbar.
        Assert.Equal(2, statusSnapshot.Progress.AllFields.Total);
        Assert.Equal(1, statusSnapshot.CurrentFieldIndex);
    }

    [Fact]
    public async Task OpenRequiredNavigation_NeverFocusesTheRequiredReadOnlyField()
    {
        // Ein leeres schreibgeschütztes Pflichtfeld zählt als offen, kann aber nicht fokussiert werden.
        // Die Navigation überspringt es und meldet das aktuelle Eingabefeld als einziges erreichbares Ziel.
        IFormDialogRuntime interpreter = CreateInterpreter(CreateRequiredReadOnlyContract(seedInstructionValue: false));
        Assert.Equal("refField", (await interpreter.GetFocusedFieldAsync()).FieldId);

        var snapshot = await interpreter.GetStatusSnapshotAsync();
        Assert.Equal(2, snapshot.OpenRequiredFieldCount);

        var result = await interpreter.TryFocusNextOpenRequiredFieldAsync();

        Assert.Equal(FocusNextOpenRequiredFieldResultKind.AlreadyOnSoleTarget, result.Kind);
        Assert.Equal("refField", (await interpreter.GetFocusedFieldAsync()).FieldId);
    }

    [Fact]
    public async Task JumpToAllValuelessReadOnlyGroup_SpeaksOnlyTheGroupIntro_AsSuccess()
    {
        // Für eine Hinweisgruppe ohne Werte wird nur der Gruppentitel zur Ausgabe übergeben.
        // Es entsteht kein Navigationsfehler, und der Eingabefokus bleibt bestehen.
        var jump = new FormReadOnlyFieldJumpFixture();
        IFormDialogRuntime interpreter = CreateInterpreter(CreateReadOnlyGroupContract(includeValuedInstruction: false));
        var context = FormReadOnlyFieldJumpFixture.CreateContext(interpreter, argument: "Hinweise");

        await jump.HandleAsync(context);

        jump.Telemetry.Verify(
            t => t.TrackNavigationError(It.IsAny<EvaluationSession>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
        var call = Assert.Single(jump.Speech.Calls);
        Assert.Equal("Feldgruppe Hinweise.", call.Text);
        Assert.Equal("refField", (await interpreter.GetFocusedFieldAsync()).FieldId);
    }
}
