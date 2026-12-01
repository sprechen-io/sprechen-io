using System.Text.Json;
using Sprechen.Contracts.FormSurfaces;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;

namespace Sprechen.Contracts.Tests.FormSurfaces.Projection;

public sealed class FormSurfaceCarriedRulesTests
{
    private readonly FormSurfaceProjectionTestContractFactory _factory = new();

    [Fact]
    public void FormSurfaceCarriedRules_From_WithUnsupportedKind_CarriesNoSide()
    {
        var constraint = _factory.CreateConstraint(
            "unsupported",
            "email",
            "custom",
            new Dictionary<string, JsonElement> { [ConstraintPropertyNames.Pattern] = _factory.ParseJsonElement("\"ignored\"") });

        var carried = CreateCarriedRules().From([constraint]);

        Assert.Equal(FieldConstraints.Empty, carried);
    }

    [Fact]
    public void FormSurfaceCarriedRules_From_WithBoundNobodyCanRead_ReportsTheBrokenContract()
    {
        // Eine unlesbare Grenze muss auffallen, damit sie nicht ersatzlos aus der Formularoberfläche entfällt.
        var constraint = CreateMinimumAgeConstraint("\"achtzehn\"");

        var error = Assert.Throws<InvalidOperationException>(() => CreateCarriedRules().From([constraint]));

        Assert.Contains("ageMin", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void FormStatedBoundReader_ReadsAWholeNumberInBothNotationsAndACalendarDay()
    {
        var reader = new FormStatedBoundReader();
        var wholeNumber = CreateMinimumAgeConstraint("18");
        var sameBoundAsText = CreateMinimumAgeConstraint("\"18\"");
        var calendarDay = CreateMinimumBirthdayConstraint("\"2026-02-28\"");

        Assert.Equal("18", reader.Read(wholeNumber, ConstraintPropertyNames.Min, boundsAreCalendarDates: false)?.MarkupText);
        Assert.Equal("18", reader.Read(sameBoundAsText, ConstraintPropertyNames.Min, boundsAreCalendarDates: false)?.MarkupText);
        Assert.Equal("2026-02-28", reader.Read(calendarDay, ConstraintPropertyNames.MinDate, boundsAreCalendarDates: true)?.MarkupText);
        Assert.Null(reader.Read(wholeNumber, ConstraintPropertyNames.Max, boundsAreCalendarDates: false));

        // Das Datumsformat allein genügt nicht; auch der Kalendertag muss existieren.
        var impossibleDay = CreateMinimumBirthdayConstraint("\"2026-02-30\"");

        Assert.Throws<InvalidOperationException>(
            () => reader.Read(impossibleDay, ConstraintPropertyNames.MinDate, boundsAreCalendarDates: true));
    }

    private static FormSurfaceCarriedRules CreateCarriedRules()
        => new(new FormConstraintPropertyReader(), new FormStatedBoundReader());

    private ConstraintDefinition CreateMinimumAgeConstraint(string valueJson)
        => _factory.CreateConstraint(
            "ageMin",
            "age",
            ConstraintKinds.Min,
            new Dictionary<string, JsonElement> { [ConstraintPropertyNames.Min] = _factory.ParseJsonElement(valueJson) });

    private ConstraintDefinition CreateMinimumBirthdayConstraint(string valueJson)
        => _factory.CreateConstraint(
            "bornAfter",
            "birthday",
            ConstraintKinds.DateMin,
            new Dictionary<string, JsonElement> { [ConstraintPropertyNames.MinDate] = _factory.ParseJsonElement(valueJson) });
}
