using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;

namespace Sprechen.Mda.Contracts.Tests.Schema;

/// <summary>
/// Prüft Serialisierung und Rücklesen aller bekannten FieldEditability-Werte sowie
/// den beidseitigen Abgleich mit EditabilityModes und dadurch mit den Schemawerten.
/// Unbekannte Eingaben werden auf Unknown abgebildet; Schreiben von Unknown schlägt fehl.
/// </summary>
public sealed class FieldEditabilityEnumAlignmentTests
{
    public static IEnumerable<object[]> KnownModes()
        => Enum.GetValues<FieldEditability>()
            .Where(m => m != FieldEditability.Unknown)
            .Select(m => new object[] { m });

    [Theory]
    [MemberData(nameof(KnownModes))]
    public void EnumValue_SerializesAsItsWireToken_AndRoundTrips(FieldEditability editability)
    {
        EnumWireAssertions.AssertRoundTrip(editability, editability.ToWireToken(), typeof(EditabilityModes));
    }

    [Fact]
    public void EnumWireValues_AreBidirectionallyAligned_WithEditabilityModesConstants()
    {
        EnumWireAssertions.AssertBidirectionalAlignment(
            Enum.GetValues<FieldEditability>().Where(value => value != FieldEditability.Unknown),
            typeof(EditabilityModes),
            value => value.ToWireToken(),
            FieldEditabilityExtensions.TryFromWireToken);
    }

    [Theory]
    [InlineData("\"UserEditable\"")]   // Der PascalCase-Name des Enums ist kein zulässiger Übertragungswert.
    [InlineData("\"nonsense\"")]
    [InlineData("\"\"")]
    [InlineData("123")]
    [InlineData("true")]
    public void Read_TolerantlyMapsUnknownOrNonStringToUnknown_WithoutThrowing(string json)
    {
        Assert.Equal(FieldEditability.Unknown, JsonSerializer.Deserialize<FieldEditability>(json));
    }

    [Fact]
    public void Write_Unknown_Throws()
    {
        Assert.ThrowsAny<JsonException>(() => JsonSerializer.Serialize(FieldEditability.Unknown));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("UserEditable")]
    [InlineData("nonsense")]
    public void TryFromWireToken_ReturnsFalseAndUnknown_ForNullWhitespaceOrUnknown(string? wire)
    {
        Assert.False(FieldEditabilityExtensions.TryFromWireToken(wire, out var editability));
        Assert.Equal(FieldEditability.Unknown, editability);
    }
}
