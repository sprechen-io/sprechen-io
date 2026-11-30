using Sprechen.Mda.Contracts.V1;
using Sprechen.Mda.Contracts.V1.FormContracts;
using Sprechen.Mda.Contracts.V1.Identifiers;
using Xunit;
using static Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant.FormLocalizationResolverTestData;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

[Collection(nameof(FormLocalizationResolverTests))]
public sealed class FormLocalizationResolverFieldGroupTitleTests
{
    [Fact]
    public void ResolveFieldGroupTitle_WhenFieldGroupIsUnknown_ReturnsFieldGroupId()
    {
        var fieldGroups = CreateFieldGroups();
        var resolver = CreateResolver("de", fieldGroups: fieldGroups);

        var result = resolver.ResolveFieldGroupTitle("nonExistentFieldGroup");

        Assert.Equal("nonExistentFieldGroup", result);
    }

    [Fact]
    public void ResolveFieldGroupTitle_WhenFieldGroupExists_ReturnsLocalizedTitle()
    {
        var fieldGroups = CreateFieldGroups(("fieldGroup1", CreateFieldGroup("Feldgruppe Eins", "Field Group One")));
        var resolver = CreateResolver("de", fieldGroups: fieldGroups);

        var result = resolver.ResolveFieldGroupTitle("fieldGroup1");

        Assert.Equal("Feldgruppe Eins", result);
    }

    [Fact]
    public void ResolveFieldGroupTitle_UsesRequestedLanguage()
    {
        var fieldGroups = CreateFieldGroups(("fieldGroup1", CreateFieldGroup("Feldgruppe Eins", "Field Group One")));
        var resolver = CreateResolver("en", fieldGroups: fieldGroups);

        var result = resolver.ResolveFieldGroupTitle("fieldGroup1");

        Assert.Equal("Field Group One", result);
    }

    private static FieldGroupDefinition CreateFieldGroup(string de, string en)
    {
        return new FieldGroupDefinition
        {
            FieldGroupId = FieldGroupId.From("fieldGroup1"),
            Title = new LocalizedText { ["de"] = de, ["en"] = en }
        };
    }
}
