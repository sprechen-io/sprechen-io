using System.Collections.Immutable;
using Sprechen.Mda.Contracts.V1.FormContracts;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormDialogRuntimeContractFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft Pflichtangaben in bedingt sichtbaren Feldgruppen. Die Pflicht gilt nur,
/// während die Gruppe sichtbar ist, und entfällt beim erneuten Ausblenden.
/// So wird keine Eingabe in einem gerade nicht angebotenen Feld verlangt.
/// </summary>
public sealed class FormConditionalGroupValidationScopeTests
{
    [Fact]
    public async Task ValidateAll_WhenGateIsDeclined_IgnoresTheRequiredEntryInTheHiddenGroup()
    {
        IFormDialogRuntime interpreter = new FormInterpreterRuntimeOwner(
            CreateGatedContract(), "de", ImmutableDictionary<string, string>.Empty);

        var declined = await interpreter.TryApplyTranscriptAsync("nein");
        Assert.True(declined.ValueCaptured);

        // Die unveränderte Pflichtregel darf das Feld in der ausgeblendeten Gruppe nicht verlangen.
        Assert.Empty(await interpreter.ValidateAllAsync());
    }

    [Fact]
    public async Task ValidateAll_WhenGateIsAccepted_DemandsTheRequiredEntryInTheNowVisibleGroup()
    {
        IFormDialogRuntime interpreter = new FormInterpreterRuntimeOwner(
            CreateGatedContract(), "de", ImmutableDictionary<string, string>.Empty);

        var accepted = await interpreter.TryApplyTranscriptAsync("ja");
        Assert.True(accepted.ValueCaptured);

        var violation = Assert.Single(await interpreter.ValidateAllAsync());
        Assert.Equal("followUpRequired", violation.ConstraintId);
        Assert.Equal("followUpField", violation.FieldId);
    }

    [Fact]
    public async Task ValidateAll_WhenAnAcceptedGateIsWithdrawn_StopsDemandingTheEntryAgain()
    {
        // Auch nach vorherigem Einblenden muss das erneute Ausblenden die Pflichtprüfung aufheben.
        // Eine nur in eine Richtung wirkende Regel würde eine nicht mehr angebotene Eingabe verlangen.
        IFormDialogRuntime interpreter = new FormInterpreterRuntimeOwner(
            CreateGatedContract(), "de", ImmutableDictionary<string, string>.Empty);

        Assert.True((await interpreter.TryApplyTranscriptAsync("ja")).ValueCaptured);
        Assert.NotEmpty(await interpreter.ValidateAllAsync());

        await interpreter.TryMoveFocusBackAsync();
        Assert.True((await interpreter.TryApplyTranscriptAsync("nein")).ValueCaptured);

        Assert.Empty(await interpreter.ValidateAllAsync());
    }

    // Das boolesche Feld steuert die Sichtbarkeit der Folgegruppe. Deren Pflichtregel hat keine
    // eigene Bedingung; die Begrenzung muss deshalb aus der Sichtbarkeit stammen.
    private static FormContract CreateGatedContract()
    {
        var contract = CreateFollowUpVisibilityContract();
        contract.Constraints.Add(CreateRequiredConstraint("followUpRequired", "followUpField", "Die Angabe fehlt noch."));
        return contract;
    }
}
