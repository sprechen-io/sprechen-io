using Moq;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.Identifiers;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormReadOnlyFieldNavigationFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(FormReadOnlyFieldNavigationTestCollection.Name)]
public sealed class FormReadOnlyFieldInputNavigationTests
{
    [Fact]
    public async Task JumpToEditableFieldLabel_StillFocuses_WithoutReadbackOrTelemetry()
    {
        // Ein Sprung zu einem Eingabefeld verschiebt den Fokus. Der Sprunghandler
        // gibt dabei keinen Text aus und meldet keinen Navigationsfehler.
        var jump = new FormReadOnlyFieldJumpFixture();
        IFormDialogRuntime interpreter = CreateInterpreter(CreateInstructionContract());
        var context = FormReadOnlyFieldJumpFixture.CreateContext(interpreter, argument: "Stadt");

        await jump.HandleAsync(context);

        Assert.Equal("cityField", (await interpreter.GetFocusedFieldAsync()).FieldId);
        Assert.Empty(jump.Speech.Calls);
        jump.Telemetry.Verify(
            t => t.TrackNavigationError(It.IsAny<EvaluationSession>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task JumpToUnknownTarget_KeepsNotFoundTelemetryAndPrompt()
    {
        var jump = new FormReadOnlyFieldJumpFixture();
        IFormDialogRuntime interpreter = CreateInterpreter(CreateInstructionContract());
        var context = FormReadOnlyFieldJumpFixture.CreateContext(interpreter, argument: "gibt es nicht");

        await jump.HandleAsync(context);

        jump.Telemetry.Verify(
            t => t.TrackNavigationError(It.IsAny<EvaluationSession>(), NavigationErrorCodes.JumpTargetNotFound, It.IsAny<string>()),
            Times.Once);
        var call = Assert.Single(jump.Speech.Calls);
        Assert.DoesNotContain(InstructionText, call.Text, StringComparison.Ordinal);
        Assert.Equal("refField", (await interpreter.GetFocusedFieldAsync()).FieldId);
    }

    [Fact]
    public async Task JumpToNameFieldVoiceHintSynonym_FocusesEditableNameField_NotTheReadOnlyGuidanceField()
    {
        // Das Eingabefeld heißt per Synonym „Vorname“, das Hinweisfeld „Vorname Erklaerung“.
        // Der genaue Sprung zu „Vorname“ bleibt beim Eingabefeld, ohne Ausgabeaufruf,
        // Aufnahme oder Navigationsfehler. Die Reihenfolge einer gesprochenen Anleitung
        // wird in diesem Test nicht ausgeführt.
        var jump = new FormReadOnlyFieldJumpFixture();
        IFormDialogRuntime interpreter = CreateInterpreter(CreateGuidedNamePairContract());
        var context = FormReadOnlyFieldJumpFixture.CreateContext(interpreter, argument: "Vorname");

        Assert.Equal("nameField", (await interpreter.GetFocusedFieldAsync()).FieldId);

        await jump.HandleAsync(context);

        Assert.Equal("nameField", (await interpreter.GetFocusedFieldAsync()).FieldId);
        Assert.Empty(jump.Speech.Calls);
        jump.Telemetry.Verify(
            t => t.TrackNavigationError(It.IsAny<EvaluationSession>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    // Der Sprungvertrag ergänzt das gemeinsame Beispiel um die Synonyme beider Felder.
    private static FormContract CreateGuidedNamePairContract()
    {
        var contract = FormVoiceCommandFieldInteractionFixture.CreateGuidedNamePairContract();
        contract.FormId = FormId.From("form");
        contract.DisplayName = new LocalizedText { ["de"] = "Formular" };
        contract.Projections = new ContractProjections
        {
            Voice = new VoiceProjection
            {
                Hints = new VoiceHintsDefinition
                {
                    FieldNameSynonyms = new Dictionary<string, SynonymSet>(StringComparer.Ordinal)
                    {
                        ["guidanceNameField"] = new()
                        {
                            PrimaryName = new LocalizedText { ["de"] = "Vorname Erklaerung" },
                            Synonyms = [new LocalizedText { ["de"] = "Vorname Erklaerung" }]
                        },
                        ["nameField"] = new()
                        {
                            PrimaryName = new LocalizedText { ["de"] = "Vorname" },
                            Synonyms = [new LocalizedText { ["de"] = "Vorname" }]
                        }
                    }
                }
            }
        };
        return contract;
    }
}
