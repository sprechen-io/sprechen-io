using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;

namespace Sprechen.Mda.Contracts.Tests.Schema;

/// <summary>
/// Prüft Serialisierung und Rücklesen bekannter PrivacyClass-Werte sowie den
/// beidseitigen Vergleich mit PrivacyClasses und darüber mit den Schemawerten.
/// Unbekannte Eingaben ergeben Unknown; dessen Serialisierung schlägt fehl.
/// </summary>
public sealed class PrivacyClassEnumAlignmentTests
{
    public static IEnumerable<object[]> KnownClasses()
        => Enum.GetValues<PrivacyClass>()
            .Where(c => c != PrivacyClass.Unknown)
            .Select(c => new object[] { c });

    [Theory]
    [MemberData(nameof(KnownClasses))]
    public void EnumValue_SerializesAsItsWireToken_AndRoundTrips(PrivacyClass privacyClass)
    {
        EnumWireAssertions.AssertRoundTrip(privacyClass, privacyClass.ToWireToken(), typeof(PrivacyClasses));
    }

    [Fact]
    public void EnumWireValues_AreBidirectionallyAligned_WithPrivacyClassesConstants()
    {
        EnumWireAssertions.AssertBidirectionalAlignment(
            Enum.GetValues<PrivacyClass>().Where(value => value != PrivacyClass.Unknown),
            typeof(PrivacyClasses),
            value => value.ToWireToken(),
            PrivacyClassExtensions.TryFromWireToken);
    }

    [Theory]
    [InlineData("\"Secret\"")]   // Der PascalCase-Name des Enums ist kein zulässiger Übertragungswert.
    [InlineData("\"nonsense\"")]
    [InlineData("\"\"")]
    [InlineData("123")]
    [InlineData("true")]
    public void Read_TolerantlyMapsUnknownOrNonStringToUnknown_WithoutThrowing(string json)
    {
        Assert.Equal(PrivacyClass.Unknown, JsonSerializer.Deserialize<PrivacyClass>(json));
    }

    [Fact]
    public void Write_Unknown_Throws()
    {
        Assert.ThrowsAny<JsonException>(() => JsonSerializer.Serialize(PrivacyClass.Unknown));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Secret")]
    [InlineData("nonsense")]
    public void TryFromWireToken_ReturnsFalseAndUnknown_ForNullWhitespaceOrUnknown(string? wire)
    {
        Assert.False(PrivacyClassExtensions.TryFromWireToken(wire, out var privacyClass));
        Assert.Equal(PrivacyClass.Unknown, privacyClass);
    }
}
