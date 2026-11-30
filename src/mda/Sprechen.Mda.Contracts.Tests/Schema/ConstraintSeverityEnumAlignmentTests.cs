using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;

namespace Sprechen.Mda.Contracts.Tests.Schema;

/// <summary>
/// Prüft Serialisierung und Rücklesen aller bekannten ConstraintSeverity-Werte sowie
/// den beidseitigen Abgleich mit SeverityLevels. Die zugehörigen Schema-Tests
/// verbinden diese Konstanten mit dem JSON-Schema. Unbekannte Eingaben werden
/// auf Unknown abgebildet; das Schreiben dieses Werts muss fehlschlagen.
/// </summary>
public sealed class ConstraintSeverityEnumAlignmentTests
{
    public static IEnumerable<object[]> KnownSeverities()
        => Enum.GetValues<ConstraintSeverity>()
            .Where(s => s != ConstraintSeverity.Unknown)
            .Select(s => new object[] { s });

    [Theory]
    [MemberData(nameof(KnownSeverities))]
    public void EnumValue_SerializesAsItsWireToken_AndRoundTrips(ConstraintSeverity severity)
    {
        EnumWireAssertions.AssertRoundTrip(severity, severity.ToWireToken(), typeof(SeverityLevels));
    }

    [Fact]
    public void EnumWireValues_AreBidirectionallyAligned_WithSeverityLevelsConstants()
    {
        EnumWireAssertions.AssertBidirectionalAlignment(
            Enum.GetValues<ConstraintSeverity>().Where(value => value != ConstraintSeverity.Unknown),
            typeof(SeverityLevels),
            value => value.ToWireToken(),
            ConstraintSeverityExtensions.TryFromWireToken);
    }

    [Theory]
    [InlineData("\"Error\"")]   // Der PascalCase-Name des Enums ist kein zulässiger Übertragungswert.
    [InlineData("\"nonsense\"")]
    [InlineData("\"\"")]
    [InlineData("123")]
    [InlineData("true")]
    public void Read_TolerantlyMapsUnknownOrNonStringToUnknown_WithoutThrowing(string json)
    {
        Assert.Equal(ConstraintSeverity.Unknown, JsonSerializer.Deserialize<ConstraintSeverity>(json));
    }

    [Fact]
    public void Write_Unknown_Throws()
    {
        Assert.ThrowsAny<JsonException>(() => JsonSerializer.Serialize(ConstraintSeverity.Unknown));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Error")]
    [InlineData("nonsense")]
    public void TryFromWireToken_ReturnsFalseAndUnknown_ForNullWhitespaceOrUnknown(string? wire)
    {
        Assert.False(ConstraintSeverityExtensions.TryFromWireToken(wire, out var severity));
        Assert.Equal(ConstraintSeverity.Unknown, severity);
    }
}
