using Sprechen.Mda.Contracts.V1.VoiceCommands;

namespace Sprechen.Mda.Contracts.Tests.Schema;

public sealed class VoiceCommandCategoryCatalogDriftTests
{
    [Fact]
    public void Catalog_RenderOrder_CoversEveryUsedCategory_WithoutDuplicates()
    {
        var renderOrder = VoiceCommandCategoryCatalog.RenderOrder;

        Assert.Equal(renderOrder.Count, renderOrder.Distinct().Count());

        var usedCategories = VoiceCommandCategoryCatalog.All.Values.ToHashSet();
        Assert.True(
            usedCategories.IsSubsetOf(renderOrder),
            "Every category that classifies a command must appear in RenderOrder.");
    }

    [Fact]
    public void Catalog_Categories_ArePartition_OverAllCommands()
    {
        var perCategoryTotal = Enum.GetValues<VoiceCommandCategory>()
            .Sum(category => VoiceCommandCategoryCatalog.All.Count(pair => pair.Value == category));

        Assert.Equal(VoiceCommandCategoryCatalog.All.Count, perCategoryTotal);
    }

    [Theory]
    [MemberData(nameof(ExpectedCategories))]
    public void Catalog_Category_MatchesExpected(string commandId, VoiceCommandCategory expected)
    {
        Assert.Equal(expected, VoiceCommandCategoryCatalog.CategoryOf(commandId));
    }

    public static IEnumerable<object[]> ExpectedCategories() =>
    [
        ..CategoryRows(
            VoiceCommandCategory.Navigation,
            "next",
            "back",
            "jumpTo",
            "nextError",
            "nextOpenRequiredField"),
        ..CategoryRows(
            VoiceCommandCategory.Monitoring,
            "repeat",
            "status",
            "summary",
            "formStatus"),
        ..CategoryRows(
            VoiceCommandCategory.Discovery,
            "help",
            "formList",
            "fieldGroupList",
            "fieldList",
            "commandList"),
        ..CategoryRows(
            VoiceCommandCategory.InputMode,
            "inputModeSpelling",
            "inputModeVoice",
            "inputModeDigits",
            "inputModeKeyboard",
            "inputModeLiteral",
            "inputModeLiteralOff",
            "digitsDeleteLastDigit",
            "digitsDeleteLastBlock",
            "digitsRepeatLastBlock",
            "digitsRedictateLastBlock"),
        ..CategoryRows(
            VoiceCommandCategory.Control,
            "submit",
            "cancel",
            "editValue",
            "acceptValue",
            "switchForm",
            "backToFormSelection",
            "backToAppSelection",
            "changeLanguage",
            "changePoliteness",
            "openApplications",
            "allowBargeInOn",
            "allowBargeInOff"),
    ];

    private static IEnumerable<object[]> CategoryRows(VoiceCommandCategory category, params string[] commandIds) =>
        commandIds.Select(commandId => new object[] { commandId, category });
}
