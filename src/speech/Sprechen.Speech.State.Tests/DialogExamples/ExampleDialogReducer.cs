using Sprechen.Speech.State;

namespace Sprechen.Speech.State.Tests.DialogExamples;

internal sealed class ExampleDialogReducer : IStateReducer<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>
{
    public StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext> Reduce(ExampleDialogState state, ExampleDialogEvent @event)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(@event);

        return @event switch
        {
            ExampleAmbiguityDetectedEvent ambiguityDetectedEvent => ExampleAmbiguityResolution.ReduceAmbiguityDetected(state, ambiguityDetectedEvent),
            ExampleUserChoiceEvent choiceEvent => ExampleAmbiguityResolution.ReduceAmbiguityChoice(state, choiceEvent),
            ExampleUserConfirmationEvent confirmationEvent => ExampleDialogConfirmation.ReduceConfirmation(state, confirmationEvent),
            ExampleUserCommandEvent commandEvent => ReduceCommand(state, commandEvent),
            ExampleUserSpelledCharEvent spelledCharEvent => ExampleSpelling.ReduceSpelledChar(state, spelledCharEvent),
            ExampleUserTextEvent textEvent => ReduceText(state, textEvent),
            _ => StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithoutEffects(state)
        };
    }

    private static StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext> ReduceCommand(
        ExampleDialogState state,
        ExampleUserCommandEvent @event)
    {
        return @event.Command switch
        {
            ExampleDialogCommand.Change => StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithEffects(
                state,
                new ExamplePromptEffect("Ok. Bitte buchstabieren an.")),
            ExampleDialogCommand.SpellingOn => ExampleSpelling.StartSpelling(state),
            ExampleDialogCommand.SpellingOff => ExampleSpelling.StopSpelling(state),
            ExampleDialogCommand.DeleteLastBlock => ExampleFourDigitCode.DeleteLastBlock(state),
            _ => StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithoutEffects(state)
        };
    }

    private static StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext> ReduceText(
        ExampleDialogState state,
        ExampleUserTextEvent @event)
    {
        if (state.IsSpellingMode)
        {
            return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithoutEffects(state);
        }

        var text = @event.Text?.Trim() ?? string.Empty;
        if (text.Length == 0)
        {
            return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithoutEffects(state);
        }

        return state.FocusField switch
        {
            ExampleFieldId.LastName => ExampleFieldInput.CommitValue(state, ExampleFieldId.LastName, ExampleFieldInput.NormalizeName(text)),
            ExampleFieldId.Street => ExampleFieldInput.CommitStreetOrSuggestPostalCity(state, text),
            ExampleFieldId.PostalCity => ExampleFieldInput.CommitValue(state, ExampleFieldId.PostalCity, text),
            ExampleFieldId.Email => ExampleFieldInput.CommitEmail(state, text),
            ExampleFieldId.FourDigitCode => ExampleFourDigitCode.CommitFourDigitCode(state, text),
            _ => StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithoutEffects(state)
        };
    }
}
