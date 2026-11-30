using Sprechen.Speech.State;

namespace Sprechen.Speech.State.Tests.DialogExamples;

internal static class ExampleDialogConfirmation
{
    internal static StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext> ReduceConfirmation(
        ExampleDialogState state,
        ExampleUserConfirmationEvent @event)
    {
        if (state.Phase == ExampleDialogPhase.AwaitingSuggestionConfirmation && state.PendingSuggestion is not null)
        {
            return @event.IsYes
                ? AcceptSuggestion(state, state.PendingSuggestion)
                : RejectSuggestion(state);
        }

        if (state.Phase == ExampleDialogPhase.AwaitingSpellingDecision)
        {
            return @event.IsYes
                ? ExampleSpelling.StartSpelling(state)
                : StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithEffects(
                    state with { Phase = ExampleDialogPhase.AwaitingInput },
                    new ExamplePromptEffect("Ok. Bitte erneut."));
        }

        return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithoutEffects(state);
    }

    private static StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext> AcceptSuggestion(
        ExampleDialogState state,
        ExampleSuggestion suggestion)
    {
        var next = state
            .WithValue(suggestion.Field, suggestion.Value)
            with
            {
                PendingSuggestion = null,
                Phase = ExampleDialogPhase.AwaitingInput
            };

        return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithEffects(
            next,
            new ExamplePromptEffect($"Übernommen für {ExampleFieldInput.GetFieldLabel(suggestion.Field)}: {suggestion.Value}."));
    }

    private static StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext> RejectSuggestion(ExampleDialogState state)
    {
        var next = state with
        {
            PendingSuggestion = null,
            Phase = ExampleDialogPhase.AwaitingInput
        };

        return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithEffects(next, new ExamplePromptEffect("Ok."));
    }
}
