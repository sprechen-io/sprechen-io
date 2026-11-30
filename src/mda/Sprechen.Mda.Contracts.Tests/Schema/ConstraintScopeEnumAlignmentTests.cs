using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Xunit;

namespace Sprechen.Mda.Contracts.Tests.Schema;

/// <summary>
/// Prüft Serialisierung und Rücklesen aller bekannten ConstraintScope-Werte sowie
/// den beidseitigen Abgleich mit ConstraintScopes. Die zugehörigen Schema-Tests
/// verbinden diese Konstanten mit dem JSON-Schema. Unbekannte Eingaben werden
/// auf Unknown abgebildet; das Schreiben dieses Werts muss fehlschlagen.
/// </summary>
public sealed class ConstraintScopeEnumAlignmentTests
{
    public static IEnumerable<object[]> KnownScopes()
        => Enum.GetValues<ConstraintScope>()
            .Where(s => s != ConstraintScope.Unknown)
            .Select(s => new object[] { s });

    [Theory]
    [MemberData(nameof(KnownScopes))]
    public void EnumValue_SerializesAsItsWireToken_AndRoundTrips(ConstraintScope scope)
    {
        EnumWireAssertions.AssertRoundTrip(scope, scope.ToWireToken(), typeof(ConstraintScopes));
    }

    [Fact]
    public void EnumWireValues_AreBidirectionallyAligned_WithConstraintScopesConstants()
    {
        EnumWireAssertions.AssertBidirectionalAlignment(
            Enum.GetValues<ConstraintScope>().Where(value => value != ConstraintScope.Unknown),
            typeof(ConstraintScopes),
            value => value.ToWireToken(),
            ConstraintScopeExtensions.TryFromWireToken);
    }

    [Theory]
    [InlineData("\"Field\"")]   // Der PascalCase-Name des Enums ist kein zulässiger Übertragungswert.
    [InlineData("\"groupOnly\"")]
    [InlineData("\"\"")]
    [InlineData("123")]
    [InlineData("true")]
    public void Read_TolerantlyMapsUnknownOrNonStringToUnknown_WithoutThrowing(string json)
    {
        Assert.Equal(ConstraintScope.Unknown, JsonSerializer.Deserialize<ConstraintScope>(json));
    }

    [Fact]
    public void Write_Unknown_Throws()
    {
        Assert.ThrowsAny<JsonException>(() => JsonSerializer.Serialize(ConstraintScope.Unknown));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Field")]
    [InlineData("groupOnly")]
    public void TryFromWireToken_ReturnsFalseAndUnknown_ForNullWhitespaceOrUnknown(string? wire)
    {
        Assert.False(ConstraintScopeExtensions.TryFromWireToken(wire, out var scope));
        Assert.Equal(ConstraintScope.Unknown, scope);
    }
}
