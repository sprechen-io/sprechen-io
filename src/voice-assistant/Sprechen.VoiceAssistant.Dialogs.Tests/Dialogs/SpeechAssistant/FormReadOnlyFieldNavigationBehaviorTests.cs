using Moq;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormReadOnlyFieldNavigationFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft Fokus, Vorlesen und Wertbehandlung einzelner schreibgeschützter Felder.
/// </summary>
[Collection(FormReadOnlyFieldNavigationTestCollection.Name)]
public sealed class FormReadOnlyFieldNavigationBehaviorTests
{
    [Fact]
    public async Task JumpToReadOnlyField_SpeaksLabelAndValue_KeepsInputFocus_AndFiresNoNavigationError()
    {
        // Ein Sprung zum Hinweisfeld liefert einen Vorlesetext, ohne den Eingabefokus
        // zu verändern oder einen Navigationsfehler zu melden. Der simulierte Sprachdienst
        // würde jeden Aufnahmeversuch als Fehler zurückweisen.
        var jump = new FormReadOnlyFieldJumpFixture();
        IFormDialogRuntime interpreter = CreateInterpreter(CreateInstructionContract());
        var context = FormReadOnlyFieldJumpFixture.CreateContext(interpreter, argument: "Hinweis");

        Assert.Equal("refField", (await interpreter.GetFocusedFieldAsync()).FieldId);

        await jump.HandleAsync(context);

        Assert.Equal("refField", (await interpreter.GetFocusedFieldAsync()).FieldId);

        jump.Telemetry.Verify(
            t => t.TrackNavigationError(It.IsAny<EvaluationSession>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);

        // Der einzige Ausgabeaufruf enthält Bezeichnung und Wert ohne Positionsangabe.
        var call = Assert.Single(jump.Speech.Calls);
        Assert.Equal($"Hinweis ist {InstructionText}", call.Text);
    }

    [Fact]
    public async Task JumpToReadOnlyFieldWithoutValue_SpeaksLocalizedNoContentPhrase()
    {
        // Beim direkten Sprung zu einem leeren Hinweisfeld enthält der Ausgabetext
        // dessen Bezeichnung und den Hinweis auf den fehlenden Inhalt.
        var jump = new FormReadOnlyFieldJumpFixture();
        IFormDialogRuntime interpreter = CreateInterpreter(CreateReadOnlyGroupContract());
        var context = FormReadOnlyFieldJumpFixture.CreateContext(interpreter, argument: "Leerhinweis");

        await jump.HandleAsync(context);

        jump.Telemetry.Verify(
            t => t.TrackNavigationError(It.IsAny<EvaluationSession>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
        var call = Assert.Single(jump.Speech.Calls);
        Assert.Equal("Leerhinweis hat keinen Inhalt.", call.Text);
        Assert.Equal("refField", (await interpreter.GetFocusedFieldAsync()).FieldId);
    }

    [Theory]
    [InlineData("Vertraulich", SensitiveText)]
    [InlineData("Geheim", RestrictedReadbackExample)]
    public async Task JumpToSensitiveOrSecretReadOnlyField_SpeaksLabelOnly_NeverValueContent(string label, string rawValue)
    {
        // Der Sprung zum vorbelegten vertraulichen Feld erteilt keine Zustimmung zum Vorlesen.
        // In diesen Fällen darf der Ausgabeaufruf nur den Hinweis auf die zurückgehaltene
        // Information enthalten, auch keine Wertendung oder Längenangabe.
        var jump = new FormReadOnlyFieldJumpFixture();
        var interpreter = CreateInterpreter(CreatePrivacyClassedReadOnlyContract());
        var context = FormReadOnlyFieldJumpFixture.CreateContext(interpreter, argument: label);

        await jump.HandleAsync(context);

        var call = Assert.Single(jump.Speech.Calls);
        // Der vollständige Textvergleich schließt auch eine Wertendung oder Längenangabe aus.
        // Die zusätzliche Prüfung macht das Fehlen des Rohwerts ausdrücklich sichtbar.
        Assert.Equal($"Zur Information. Das Feld {label} wird nicht automatisch vorgelesen.", call.Text);
        Assert.DoesNotContain(rawValue, call.Text, StringComparison.Ordinal);
        jump.Telemetry.Verify(
            t => t.TrackNavigationError(It.IsAny<EvaluationSession>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task DirectFocus_OnReadOnlyField_IsRefused_AndFocusStaysPut()
    {
        // Die direkte Fokussetzung lehnt das Hinweisfeld ab und lässt den bisherigen Fokus bestehen.
        IFormDialogRuntime interpreter = CreateInterpreter(CreateInstructionContract());
        Assert.Equal("refField", (await interpreter.GetFocusedFieldAsync()).FieldId);

        Assert.False(await interpreter.TrySetFocusToFieldIdAsync("instructionField"));
        Assert.Equal("refField", (await interpreter.GetFocusedFieldAsync()).FieldId);
    }

    [Fact]
    public async Task RequiredReadOnlyFieldWithValue_CountsCompleted_LikeToday()
    {
        // Der vorbelegte Wert erfüllt das schreibgeschützte Pflichtfeld.
        // Damit bleibt nur das leere bearbeitbare Pflichtfeld offen.
        IFormDialogRuntime interpreter = CreateInterpreter(CreateRequiredReadOnlyContract(seedInstructionValue: true));

        var snapshot = await interpreter.GetStatusSnapshotAsync();

        Assert.Equal(1, snapshot.OpenRequiredFieldCount);
    }

    [Fact]
    public async Task Summary_OmitsTheReadOnlyFieldValue()
    {
        // Die Zusammenfassung enthält Eingabeantworten; der vorbelegte Hinweiswert gehört nicht dazu.
        IFormDialogRuntime interpreter = CreateInterpreter(CreateInstructionContract());

        var items = await interpreter.BuildSummaryItemsAsync();

        Assert.DoesNotContain(items, item => item.FieldId == "instructionField");
    }

    [Theory]
    [InlineData("sensitiveField")]
    [InlineData("secretField")]
    public async Task OnDemandReadbackProjection_WithholdsSensitiveAndSecretValues(string fieldId)
    {
        // Die Projektion der hier vorbelegten sensiblen und geheimen Werte liefert
        // Withheld und keinen Vorlesewert. Eine Zustimmung zum Vorlesen ist nicht gesetzt.
        var interpreter = CreateInterpreter(CreatePrivacyClassedReadOnlyContract());
        var projector = new FormReadOnlyFieldReadbackProjector(interpreter, interpreter, interpreter, interpreter, "de");

        var readback = await projector.ProjectFieldReadbackAsync(fieldId);

        Assert.Equal(FormSpokenValueProjectionStatus.Withheld, readback.Status);
        Assert.Null(readback.SpokenValue);
    }
}

[CollectionDefinition(Name)]
public sealed class FormReadOnlyFieldNavigationTestCollection
{
    public const string Name = "Form read-only field navigation";
}
