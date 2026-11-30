using Sprechen.Speech.State;

namespace Sprechen.Speech.State.Tests.DialogExamples;

internal static class ExampleAmbiguityResolution
{
    internal static StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext> ReduceAmbiguityDetected(
        ExampleDialogState state,
        ExampleAmbiguityDetectedEvent @event)
    {
        var next = state with
        {
            FocusField = @event.Field,
            PendingAmbiguity = new ExampleAmbiguity(@event.Field, @event.OptionOne, @event.OptionTwo),
            PendingSuggestion = null,
            Phase = ExampleDialogPhase.AwaitingAmbiguityChoice,
            IsSpellingMode = false,
            SpellingBuffer = string.Empty
        };

        var prompt = $"Ich habe zwei Möglichkeiten: eins >{@event.OptionOne}<, zwei >{@event.OptionTwo}<. Bitte eins oder zwei.";
        return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithEffects(next, new ExamplePromptEffect(prompt));
    }

    internal static StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext> ReduceAmbiguityChoice(
        ExampleDialogState state,
        ExampleUserChoiceEvent @event)
    {
        var ambiguity = state.PendingAmbiguity;
        if (ambiguity is null)
        {
            return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithoutEffects(state);
        }

        var chosen = @event.Option switch
        {
            1 => ambiguity.OptionOne,
            2 => ambiguity.OptionTwo,
            _ => null
        };

        if (string.IsNullOrWhiteSpace(chosen))
        {
            return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithEffects(
                state,
                new ExamplePromptEffect("Bitte eins oder zwei."));
        }

        chosen = ExampleFieldInput.NormalizeFieldValue(ambiguity.Field, chosen);

        var next = state
            .WithValue(ambiguity.Field, chosen)
            with
            {
                FocusField = ambiguity.Field,
                PendingAmbiguity = null,
                Phase = ExampleDialogPhase.AwaitingInput
            };

        var prompt = $"Übernommen: {chosen}.";
        return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithEffects(next, new ExamplePromptEffect(prompt));
    }
}
