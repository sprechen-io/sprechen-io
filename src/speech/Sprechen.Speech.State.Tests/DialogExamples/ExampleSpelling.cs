using Sprechen.Speech.State;

namespace Sprechen.Speech.State.Tests.DialogExamples;

internal static class ExampleSpelling
{
    internal static StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext> StartSpelling(ExampleDialogState state)
    {
        if (state.IsSpellingMode)
        {
            return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithoutEffects(state);
        }

        var next = state with
        {
            IsSpellingMode = true,
            SpellingBuffer = string.Empty,
            PendingAmbiguity = null,
            PendingSuggestion = null,
            Phase = ExampleDialogPhase.AwaitingInput
        };

        return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithEffects(next, new ExamplePromptEffect("Buchstabieren an."));
    }

    internal static StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext> StopSpelling(ExampleDialogState state)
    {
        if (!state.IsSpellingMode)
        {
            return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithoutEffects(state);
        }

        var rawValue = state.SpellingBuffer.Trim();
        var normalized = ExampleFieldInput.NormalizeFieldValue(state.FocusField, rawValue);

        if (state.FocusField == ExampleFieldId.Email && !ExampleFieldInput.IsValidEmail(normalized))
        {
            var invalidState = state with
            {
                IsSpellingMode = false,
                SpellingBuffer = string.Empty,
                Phase = ExampleDialogPhase.AwaitingSpellingDecision
            };

            return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithEffects(
                invalidState,
                new ExamplePromptEffect($"E-Mail: ungültiges Format. Beispiel: {ExampleFieldInput.EmailExample}. Möchten Sie buchstabieren?"));
        }

        var next = state
            .WithValue(state.FocusField, normalized)
            with
            {
                IsSpellingMode = false,
                SpellingBuffer = string.Empty,
                Phase = ExampleDialogPhase.AwaitingInput
            };

        return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithEffects(
            next,
            new ExamplePromptEffect($"Übernommen für {ExampleFieldInput.GetFieldLabel(state.FocusField)}: {normalized}."));
    }

    internal static StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext> ReduceSpelledChar(
        ExampleDialogState state,
        ExampleUserSpelledCharEvent @event)
    {
        if (!state.IsSpellingMode)
        {
            return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithoutEffects(state);
        }

        var next = state with
        {
            SpellingBuffer = state.SpellingBuffer + @event.Character
        };

        return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithoutEffects(next);
    }
}
