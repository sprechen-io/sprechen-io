using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;

namespace Sprechen.Mda.Contracts.Tests.Schema;

/// <summary>
/// Prüft Serialisierung und Rücklesen aller bekannten ConstraintKind-Werte sowie
/// den beidseitigen Abgleich mit ConstraintKinds. Die zugehörigen Schema-Tests
/// verbinden diese Konstanten mit dem JSON-Schema. Unbekannte Eingaben werden
/// auf Unknown abgebildet; das Schreiben dieses Werts muss fehlschlagen.
/// </summary>
public sealed class ConstraintKindEnumAlignmentTests
{
    public static IEnumerable<object[]> KnownKinds()
        => Enum.GetValues<ConstraintKind>()
            .Where(k => k != ConstraintKind.Unknown)
            .Select(k => new object[] { k });

    [Theory]
    [MemberData(nameof(KnownKinds))]
    public void EnumValue_SerializesAsItsWireToken_AndRoundTrips(ConstraintKind kind)
    {
        EnumWireAssertions.AssertRoundTrip(kind, kind.ToWireToken(), typeof(ConstraintKinds));
    }

    [Fact]
    public void EnumWireValues_AreBidirectionallyAligned_WithConstraintKindsConstants()
    {
        EnumWireAssertions.AssertBidirectionalAlignment(
            Enum.GetValues<ConstraintKind>().Where(value => value != ConstraintKind.Unknown),
            typeof(ConstraintKinds),
            value => value.ToWireToken(),
            ConstraintKindExtensions.TryFromWireToken);
    }

    [Theory]
    [InlineData("\"Required\"")]   // Der PascalCase-Name des Enums ist kein zulässiger Übertragungswert.
    [InlineData("\"nonsense\"")]
    [InlineData("\"\"")]
    [InlineData("123")]
    [InlineData("true")]
    public void Read_TolerantlyMapsUnknownOrNonStringToUnknown_WithoutThrowing(string json)
    {
        Assert.Equal(ConstraintKind.Unknown, JsonSerializer.Deserialize<ConstraintKind>(json));
    }

    [Fact]
    public void Write_Unknown_Throws()
    {
        Assert.ThrowsAny<JsonException>(() => JsonSerializer.Serialize(ConstraintKind.Unknown));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Required")]
    [InlineData("nonsense")]
    public void TryFromWireToken_ReturnsFalseAndUnknown_ForNullWhitespaceOrUnknown(string? wire)
    {
        Assert.False(ConstraintKindExtensions.TryFromWireToken(wire, out var kind));
        Assert.Equal(ConstraintKind.Unknown, kind);
    }
}
