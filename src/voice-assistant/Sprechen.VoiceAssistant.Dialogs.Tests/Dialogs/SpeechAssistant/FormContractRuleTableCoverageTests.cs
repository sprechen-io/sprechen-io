using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;

using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormContractRuleTableScenario;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormContractRuleEvaluationTableTests))]
public sealed class FormContractRuleTableCoverageTests
{
    private static readonly TimeSpan PatternMatchTimeout = TimeSpan.FromSeconds(1);

    [Fact]
    public void Table_ExercisesWhatCouldDifferBetweenTheEngines()
    {
        using var table = LoadTable();
        var cases = table.RootElement.GetProperty("patternRuleCases").EnumerateArray().ToArray();

        // Die Tabelle muss mindestens einen Unterschied zwischen Teiltreffer und vollständigem Mustertreffer erkennen.
        Assert.True(
            cases.Any(authoredCase => Disagrees(authoredCase, Pattern(authoredCase))),
            "No authored case separates matching the whole value from searching inside it, so a channel that searched would stay green.");

        // Ohne Gruppierung wird ja|nein durch äußere Anker zu „beginnt mit ja oder endet mit nein“.
        // Ein Tabellenfall muss diese falsche Verankerung erkennen.
        Assert.True(
            cases.Any(authoredCase => Disagrees(authoredCase, $@"\A{Pattern(authoredCase)}\z")),
            "No authored case separates anchoring the pattern as a whole from anchoring it ungrouped, so a channel that dropped the group would stay green.");

        // Die Leerwertfälle müssen die Pflichtregel verletzen, andere Wertregeln hingegen nicht.
        // Leere Zeichenketten und ausschließlich Leerzeichen müssen vertreten sein.
        var blankCases = table.RootElement.GetProperty("blankValueCases").EnumerateArray().ToArray();
        Assert.All(blankCases, authoredCase => Assert.True(
            (authoredCase.GetProperty("ruleKind").GetString() == ConstraintKinds.Required)
                == authoredCase.GetProperty("expectedBroken").GetBoolean(),
            "A blank field breaks the rule that says it may not be blank and no rule about its value; a row that expects otherwise contradicts the model."));
        Assert.True(
            blankCases.Any(authoredCase => authoredCase.GetProperty("value").GetString()!.Length == 0)
                && blankCases.Any(authoredCase => authoredCase.GetProperty("value").GetString() is { Length: > 0 } spaces && spaces.Trim().Length == 0),
            "No authored case separates a field that was never filled from one that carries only spaces, so a channel that answered only the first would stay green.");

        // Auch leere Werte anderer Typen müssen vorkommen; reine Textfälle würden
        // eine fehlerhafte Leerheitsprüfung bei Zahlen nicht erkennen.
        Assert.True(
            blankCases.Any(authoredCase => authoredCase.TryGetProperty("valueTypeKind", out var kind) && kind.GetString() != ValueTypeKinds.String),
            "No authored case holds a field whose value is not text, so a channel that answered emptiness only where the capture is text would stay green.");
        Assert.True(
            blankCases.Any(authoredCase => authoredCase.GetProperty("ruleKind").GetString() == ConstraintKinds.Required),
            "No authored case states the one rule a blank field does break, so a channel that reported nothing at all on an empty field would stay green.");

        // Die Tabelle muss Typgrenzen prüfen, etwa Bruchzahlen in Ganzzahlfeldern
        // und Zeichenketten in Datumsform, die kein gültiges Kalenderdatum sind.
        var boundedCases = table.RootElement.GetProperty("boundedRuleCases").EnumerateArray().ToArray();
        Assert.True(
            boundedCases.Any(authoredCase => authoredCase.GetProperty("expectedBroken").GetBoolean()
                && ALenientReadingWouldSitInsideTheBounds(authoredCase)),
            "No authored case separates reading a capture as the kind the field holds from reading it as any number its text could mean, so a channel that took a fractional capture for a whole number would stay green.");
        Assert.True(
            boundedCases.Any(authoredCase => authoredCase.GetProperty("expectedBroken").GetBoolean()
                && HasTheShapeOfADateWithoutBeingOne(authoredCase)),
            "No authored case separates a date from a capture that only has the shape of one, so a channel that let a day the calendar does not have roll into the next month would stay green.");

        // Numerische Grenzen können als JSON-Zahl oder dezimale Zeichenkette vorliegen.
        // Mindestens ein Fall muss die zweite Darstellung prüfen.
        Assert.True(
            boundedCases.Any(authoredCase => new[] { ConstraintPropertyNames.Min, ConstraintPropertyNames.Max }
                .Any(boundName => authoredCase.TryGetProperty(boundName, out var bound) && bound.ValueKind == JsonValueKind.String)),
            "No authored case states a bound in the decimal-string notation the contract vocabulary allows, so a channel that read only the JSON number notation would stay green.");

        // Ein Testwert außerhalb des modellierten Ganzzahlbereichs deckt unterschiedliche Zahlenbreiten der Laufzeiten auf.
        Assert.True(
            boundedCases.Any(authoredCase => authoredCase.GetProperty("expectedBroken").GetBoolean()
                && IsAWholeNumberBeyondTheModeledWidth(authoredCase.GetProperty("value").GetString()!)),
            "No authored case holds a whole number wider than a field can carry, so a channel that stopped at a different width would stay green.");

        // Auch Regeln mit nur einer Grenze müssen vorkommen; reine Bereichsregeln decken ihre Verarbeitung nicht ab.
        Assert.True(
            boundedCases.Any(authoredCase => StatesItsBoundAlone(authoredCase)),
            "No authored case states a bound on a rule kind that carries that bound alone, so a channel that evaluated only the rule kinds naming both bounds would stay green.");

        // Ungültige Grenzen müssen auch als JSON-Zahl und bei mehreren Regelarten vorkommen.
        // Sonst könnte ein Auswerter nur offensichtlich nicht numerische Grenzen zurückweisen.
        var unreadableBoundCases = table.RootElement.GetProperty("unreadableBoundCases").EnumerateArray().ToArray();
        Assert.True(
            unreadableBoundCases.Any(authoredCase => AuthoredBounds(authoredCase)
                .Any(bound => bound.ValueKind == JsonValueKind.Number)),
            "No authored case states an unreadable bound as a JSON number, so a channel that refused only a bound that is not a number at all would stay green.");
        Assert.True(
            unreadableBoundCases.Select(authoredCase => authoredCase.GetProperty("ruleKind").GetString()).Distinct().Count() > 1,
            "No authored case carries an unreadable bound on more than one rule kind, so a channel that reported one kind and dropped the other would stay green.");

        // Auch eine einzelne ungültige Grenze muss als Vertragsfehler erkennbar sein.
        // Würde sie entfallen, bliebe von dieser Regel keine wirksame Grenze übrig.
        Assert.True(
            unreadableBoundCases.Any(authoredCase => StatesItsBoundAlone(authoredCase)),
            "No authored case carries an unreadable bound on a rule kind that states that bound alone, so a channel that refused one only where a second bound remained would stay green.");

        // Die Ableitung aus Werttypen wird ebenfalls gegen unabhängige Sollregeln geprüft.
        var valueTypeCases = table.RootElement.GetProperty("valueTypeStatedRuleCases").EnumerateArray().ToArray();
        var statedRules = valueTypeCases.SelectMany(authoredCase => authoredCase.GetProperty("expectedRules").EnumerateArray()).ToArray();

        // Eine lesbare Grenze als dezimale Zeichenkette muss auch bei der Regelableitung vorkommen.
        Assert.True(
            statedRules.Any(rule => rule.GetProperty("bound") is { ValueKind: JsonValueKind.String } bound
                && int.TryParse(bound.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out _)),
            "No authored value type states a readable bound in the decimal-string notation, so a channel that derived a rule only from the JSON number notation would stay green.");

        // Eine unlesbare Grenze darf bei der Ableitung nicht unbemerkt entfallen.
        Assert.True(
            statedRules.Any(rule => rule.GetProperty("bound") is { ValueKind: JsonValueKind.String } bound
                && !int.TryParse(bound.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out _)),
            "No authored value type states a bound nobody can read, so a channel that dropped one while deriving would stay green.");

        // Zwei Grenzen eines Werttyps müssen als getrennte Regeln mit eigenen Kennungen vorkommen.
        // So bleiben die einzelnen Verstöße zuordenbar.
        Assert.True(
            valueTypeCases.Any(authoredCase => authoredCase.GetProperty("expectedRules").GetArrayLength() > 1
                && authoredCase.GetProperty("expectedRules").EnumerateArray()
                    .Select(rule => rule.GetProperty("constraintId").GetString())
                    .Distinct(StringComparer.Ordinal)
                    .Count() > 1),
            "No authored value type states two bounds as two rules with their own identities, so a channel that folded them into one would stay green.");

        // Zusätzliche Eigenschaften ohne definierte Regel dürfen keine erfundene Regel erzeugen.
        Assert.True(
            valueTypeCases.Any(authoredCase => authoredCase.GetProperty("expectedRules").GetArrayLength() == 0
                && authoredCase.GetProperty("valueType").EnumerateObject()
                    .Any(property => property.Name != ValueTypePropertyNames.Kind)),
            "No authored value type carries something that is not a rule of this vocabulary, so a channel that invented a rule kind for it would stay green.");
    }

    private static IEnumerable<JsonElement> AuthoredBounds(JsonElement authoredCase)
        => new[] { ConstraintPropertyNames.Min, ConstraintPropertyNames.Max, ConstraintPropertyNames.MinDate, ConstraintPropertyNames.MaxDate }
            .Where(boundName => authoredCase.TryGetProperty(boundName, out _))
            .Select(boundName => authoredCase.GetProperty(boundName));

    // Prüft, ob eine großzügige Gleitkommaauslegung des Texts innerhalb der angegebenen Grenzen läge.
    private static bool ALenientReadingWouldSitInsideTheBounds(JsonElement authoredCase)
    {
        if (authoredCase.GetProperty("ruleKind").GetString() != ConstraintKinds.Range
            || !double.TryParse(authoredCase.GetProperty("value").GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var lenientlyRead))
        {
            return false;
        }

        return (!authoredCase.TryGetProperty(ConstraintPropertyNames.Min, out var min) || lenientlyRead >= ReadLeniently(min))
            && (!authoredCase.TryGetProperty(ConstraintPropertyNames.Max, out var max) || lenientlyRead <= ReadLeniently(max));
    }

    // Liest die Grenze absichtlich großzügig als double für die Gegenprobe.
    private static double ReadLeniently(JsonElement bound)
        => bound.ValueKind == JsonValueKind.Number
            ? bound.GetDouble()
            : double.TryParse(bound.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : double.NaN;

    // Erkennt Ganzzahlen innerhalb von Int64, aber außerhalb des modellierten Int32-Bereichs.
    private static bool IsAWholeNumberBeyondTheModeledWidth(string value)
        => long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var asWholeNumber)
            && (asWholeNumber > int.MaxValue || asWholeNumber < int.MinValue);

    private static bool HasTheShapeOfADateWithoutBeingOne(JsonElement authoredCase)
    {
        var value = authoredCase.GetProperty("value").GetString()!;
        return Regex.IsMatch(value, @"^\d{4}-\d{2}-\d{2}$", RegexOptions.None, PatternMatchTimeout)
            && !DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
    }

    // Prüft, ob diese alternative Musterauslegung der Solltabelle widerspricht.
    private static bool Disagrees(JsonElement authoredCase, string asRead)
        => Regex.IsMatch(authoredCase.GetProperty("value").GetString()!, asRead, RegexOptions.None, PatternMatchTimeout)
            == authoredCase.GetProperty("expectedBroken").GetBoolean();
}
