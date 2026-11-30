using System.Text.Json;
using static Sprechen.Mda.Contracts.Tests.Schema.ConstantSchemaAlignmentTests;

namespace Sprechen.Mda.Contracts.Tests.Schema;

internal static class EnumWireAssertions
{
    internal delegate bool TryParseWireValue<TEnum>(string wireValue, out TEnum value) where TEnum : struct, Enum;

    internal static void AssertRoundTrip<TEnum>(TEnum value, string wireValue, Type constantsType)
        where TEnum : struct, Enum
    {
        // Die am Enum registrierten Konverter werden ohne zusätzliche Testoptionen geprüft.
        Assert.Equal($"\"{wireValue}\"", JsonSerializer.Serialize(value));
        Assert.Equal(value, JsonSerializer.Deserialize<TEnum>($"\"{wireValue}\""));
        Assert.Contains(wireValue, GetPublicConstStringValues(constantsType));
    }

    internal static void AssertBidirectionalAlignment<TEnum>(
        IEnumerable<TEnum> values,
        Type constantsType,
        Func<TEnum, string> toWireValue,
        TryParseWireValue<TEnum> tryParse)
        where TEnum : struct, Enum
    {
        var enumName = typeof(TEnum).Name;
        var constantsName = constantsType.Name;
        var enumWireValues = values.Select(toWireValue).ToHashSet(StringComparer.Ordinal);
        var constants = GetPublicConstStringValues(constantsType);

        Assert.True(enumWireValues.SetEquals(constants),
            $"{enumName} wire values [{string.Join(", ", enumWireValues.OrderBy(v => v))}] " +
            $"must equal {constantsName} constants [{string.Join(", ", constants.OrderBy(v => v))}].");

        foreach (var constant in constants)
        {
            Assert.True(tryParse(constant, out var value),
                $"{constantsName} constant '{constant}' must map back to a value of {enumName}.");
            Assert.Equal(constant, toWireValue(value));
        }
    }
}
