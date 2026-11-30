using Sprechen.Mda.Contracts.V1;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormAdditionalFieldProposalPolicyTestFixture;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

/// <summary>
/// Prüft zulässige Ziele, lesbare Werte, geschütztes Vorlesen und den Zustand bei der Vorbereitung.
/// </summary>
[Collection(nameof(FormAdditionalFieldProposalPolicyTests))]
public sealed class FormAdditionalFieldProposalPolicyTests
{
    [Fact]
    public async Task Prepare_WhenTargetIsDeclaredReadOnly_ReturnsUnavailableWithoutOfferOrToken()
    {
        IFormDialogAdditionalFieldProposalRuntime interpreter = CreateInterpreter(CreateContract(cityEditability: FieldEditability.ReadOnly));

        var preparation = await interpreter.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());

        Assert.Equal(FormAdditionalFieldProposalPreparationStatus.Unavailable, preparation.Status);
        Assert.Null(preparation.SpokenOffer);
        Assert.Null(preparation.CommitToken);
    }

    [Fact]
    public async Task Prepare_WhenTargetIsComputed_ReturnsUnavailable()
    {
        IFormDialogAdditionalFieldProposalRuntime interpreter = CreateInterpreter(CreateContract(cityEditability: FieldEditability.Computed));

        var preparation = await interpreter.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());

        Assert.Equal(FormAdditionalFieldProposalPreparationStatus.Unavailable, preparation.Status);
    }

    [Fact]
    public async Task Prepare_WhenVoiceInputIsForbidden_ReturnsUnavailable()
    {
        IFormDialogAdditionalFieldProposalRuntime interpreter = CreateInterpreter(CreateContract(forbidCityVoiceInput: true));

        var preparation = await interpreter.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());

        Assert.Equal(FormAdditionalFieldProposalPreparationStatus.Unavailable, preparation.Status);
    }

    [Fact]
    public async Task Prepare_WhenValueIsNotReadableForTheBoundType_ReturnsInvalid()
    {
        IFormDialogAdditionalFieldProposalRuntime interpreter = CreateInterpreter(CreateContract(cityIsInteger: true));

        var preparation = await interpreter.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());

        Assert.Equal(FormAdditionalFieldProposalPreparationStatus.Invalid, preparation.Status);
        Assert.Null(preparation.CommitToken);
    }

    [Fact]
    public async Task Prepare_WhenReadbackIsForbidden_OffersMaskedWordingInsteadOfTheValue()
    {
        IFormDialogAdditionalFieldProposalRuntime interpreter = CreateInterpreter(CreateContract(protectCityReadback: true));

        var preparation = await interpreter.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());

        Assert.Equal(FormAdditionalFieldProposalPreparationStatus.Prepared, preparation.Status);
        Assert.NotNull(preparation.SpokenOffer);
        Assert.DoesNotContain("Berlin", preparation.SpokenOffer, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Prepare_LeavesValuesAndStateRevisionUnchanged()
    {
        var interpreter = CreateInterpreter(CreateContract());
        IFormDialogAdditionalFieldProposalRuntime proposals = interpreter;
        var revisionBefore = interpreter.MutableState.StateRevision;
        var valuesBefore = await ((IFormDialogTrustedValueState)interpreter).GetValuesSnapshotAsync();

        var preparation = await proposals.PrepareAdditionalFieldProposalAsync(CreateCityCandidate());

        Assert.Equal(FormAdditionalFieldProposalPreparationStatus.Prepared, preparation.Status);
        Assert.Equal(revisionBefore, interpreter.MutableState.StateRevision);
        Assert.Equal(valuesBefore, await ((IFormDialogTrustedValueState)interpreter).GetValuesSnapshotAsync());
    }
}
