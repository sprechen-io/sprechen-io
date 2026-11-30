using Sprechen.Speech.State;

namespace Sprechen.Speech.State.Tests.DialogExamples;

internal static class ExampleFieldInput
{
    internal const string EmailExample = "name@beispiel.de";

    internal static StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext> CommitStreetOrSuggestPostalCity(
        ExampleDialogState state,
        string input)
    {
        if (!TrySplitStreetAndPostalCity(input, out var street, out var postalCity))
        {
            return CommitValue(state, ExampleFieldId.Street, input);
        }

        var next = state
            .WithValue(ExampleFieldId.Street, street)
            with
            {
                PendingSuggestion = new ExampleSuggestion(ExampleFieldId.PostalCity, postalCity),
                Phase = ExampleDialogPhase.AwaitingSuggestionConfirmation
            };

        var prompt = $"Übernommen für Straße: {street}. Soll ich {postalCity} als PLZ/Ort übernehmen? Ja oder Nein.";
        return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithEffects(next, new ExamplePromptEffect(prompt));
    }

    private static bool TrySplitStreetAndPostalCity(string input, out string street, out string postalCity)
    {
        ArgumentNullException.ThrowIfNull(input);

        var parts = input.Split(',', 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2)
        {
            street = string.Empty;
            postalCity = string.Empty;
            return false;
        }

        street = parts[0].TrimEnd('.', ';');
        postalCity = parts[1].TrimEnd('.', ';');
        return street.Length > 0 && postalCity.Length > 0;
    }

    internal static StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext> CommitValue(
        ExampleDialogState state,
        ExampleFieldId field,
        string value)
    {
        value = NormalizeFieldValue(field, value);

        var next = state
            .WithValue(field, value)
            with
            {
                FocusField = field,
                Phase = ExampleDialogPhase.AwaitingInput
            };

        return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithEffects(
            next,
            new ExamplePromptEffect($"Übernommen für {GetFieldLabel(field)}: {value}."));
    }

    internal static string NormalizeFieldValue(ExampleFieldId field, string value)
    {
        value = value.Trim();

        return field switch
        {
            ExampleFieldId.LastName => NormalizeName(value),
            ExampleFieldId.Email => value.ToLowerInvariant(),
            _ => value
        };
    }

    internal static string NormalizeName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var lower = value.ToLowerInvariant();

        return lower.Length switch
        {
            1 => lower.ToUpperInvariant(),
            _ => char.ToUpperInvariant(lower[0]) + lower[1..]
        };
    }

    internal static string GetFieldLabel(ExampleFieldId field)
    {
        return field switch
        {
            ExampleFieldId.LastName => "Nachname",
            ExampleFieldId.Street => "Straße",
            ExampleFieldId.PostalCity => "PLZ/Ort",
            ExampleFieldId.Email => "E-Mail",
            ExampleFieldId.FourDigitCode => "Code",
            _ => field.ToString()
        };
    }

    internal static StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext> CommitEmail(ExampleDialogState state, string email)
    {
        if (!IsValidEmail(email))
        {
            var next = state with
            {
                Phase = ExampleDialogPhase.AwaitingSpellingDecision
            };

            return StateUpdate<ExampleDialogState, ExampleDialogEvent, ExampleDialogContext>.WithEffects(
                next,
                new ExamplePromptEffect($"E-Mail: ungültiges Format. Beispiel: {EmailExample}. Möchten Sie buchstabieren?"));
        }

        return CommitValue(state, ExampleFieldId.Email, email.ToLowerInvariant());
    }

    internal static bool IsValidEmail(string email)
    {
        ArgumentNullException.ThrowIfNull(email);

        var atIndex = email.IndexOf('@');
        if (atIndex <= 0 || atIndex == email.Length - 1)
        {
            return false;
        }

        var dotIndex = email.LastIndexOf('.');
        if (dotIndex <= atIndex + 1 || dotIndex == email.Length - 1)
        {
            return false;
        }

        return true;
    }
}
