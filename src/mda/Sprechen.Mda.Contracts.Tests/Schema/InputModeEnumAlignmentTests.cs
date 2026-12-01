using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;

namespace Sprechen.Mda.Contracts.Tests.Schema;

/// <summary>
/// Prüft Serialisierung und Rücklesen der InputMode-Werte sowie die Ablehnung
/// unbekannter Eingaben. Der beidseitige Vergleich mit InputModes ergänzt deren
/// Schemaabgleich; Übertragungswerte kommen aus dem Konverter statt aus Enum-Namen.
/// </summary>
public sealed class InputModeEnumAlignmentTests
{
    public static IEnumerable<object[]> AllModes()
        => Enum.GetValues<InputMode>().Select(m => new object[] { m });

    [Theory]
    [MemberData(nameof(AllModes))]
    public void EnumValue_SerializesAsItsWireString_AndRoundTrips(InputMode mode)
    {
        EnumWireAssertions.AssertRoundTrip(mode, mode.ToWireValue(), typeof(InputModes));
    }

    [Fact]
    public void EnumWireValues_AreBidirectionallyAligned_WithInputModesConstants()
    {
        EnumWireAssertions.AssertBidirectionalAlignment(
            Enum.GetValues<InputMode>(),
            typeof(InputModes),
            value => value.ToWireValue(),
            InputModeExtensions.TryFromWireValue);
    }

    [Theory]
    [InlineData("\"Voice\"")]   // Der PascalCase-Name des Enums ist kein zulässiger Übertragungswert.
    [InlineData("\"unknown\"")]
    [InlineData("\"\"")]
    [InlineData("123")]
    [InlineData("true")]
    public void Read_FailsClosed_OnNonStringOrUnknownValue(string json)
    {
        Assert.ThrowsAny<JsonException>(() => JsonSerializer.Deserialize<InputMode>(json));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Voice")]
    [InlineData("nonsense")]
    public void TryFromWireValue_RejectsNullWhitespaceAndUnknown(string? wire)
    {
        Assert.False(InputModeExtensions.TryFromWireValue(wire, out _));
    }
}
