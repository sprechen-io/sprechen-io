using Sprechen.Speech.App.Contracts.Dialogs.VoiceInterface;
using Sprechen.Speech.App.Contracts.Services;
using Xunit;
using static Sprechen.Voice.Tests.Services.VoiceInterfaceResourceCatalog;

namespace Sprechen.Voice.Tests.Services;

[Collection(nameof(VoiceInterfaceResourceCatalogAlignmentTests))]
public sealed class VoiceInterfaceResourceCatalogAlignmentTests
{
    [Fact]
    public void EmbeddedVoiceResourceCatalog_ContainsAllVoiceShellResourceIds()
    {
        var resourceIds = LoadResourceIds();

        foreach (var resourceId in CanonicalVoiceShellResourceIds())
        {
            Assert.Contains(resourceId, resourceIds);
        }
    }

    [Fact]
    public void EmbeddedVoiceResourceCatalog_ContainsNonEmptyLocalizedTextsForAllRequiredVoiceShellResources()
    {
        foreach (var resourceId in CanonicalVoiceShellResourceIds())
        {
            var localizedTexts = LoadLocalizedTexts(resourceId);

            foreach (var language in VoiceInterfaceModelCatalog.SupportedLanguages)
            {
                Assert.True(
                    localizedTexts.TryGetValue(language, out var text),
                    $"Resource '{resourceId}' is missing language '{language}'.");
                Assert.False(
                    string.IsNullOrWhiteSpace(text),
                    $"Resource '{resourceId}' has empty text for language '{language}'.");
            }
        }
    }

    [Fact]
    public void VoiceShellResourceInventory_PartitionsAreExactAndPairwiseDisjoint()
    {

        string[] expectedActive =
        [
            "sessionSetup.earconsIntro",
            "sessionSetup.earcon.flowListening",
            "sessionSetup.earcon.flowProcessing",
            "sessionSetup.earcon.validationSuccess",
            "sessionSetup.earcon.voiceInputMicOff",
            "sessionSetup.earcon.voiceInputMicOn",
            "sessionSetup.wakeWords.prompt",
            "sessionSetup.wakeWords.askNew",
            "sessionSetup.wakeWords.notRecognized",
            "sessionSetup.wakeWords.confirm",
            "sessionSetup.wakeWords.saved",
            "settings.loading",
            "settings.sessionLanguage.summary",
            "settings.enabled",
            "settings.disabled",
            "settings.audio.volumeTest",
        ];
        string[] expectedCatalogOnly =
        [
            "sessionSetup.earcon.structureStepTransition",
            "sessionSetup.earcon.structureBoundary",
        ];
        // Ressourcen ohne zugeordneten Wiedergabeaufrufer gehören nicht zur aktiven Earcon-Einführung.

        string[] expectedProducerless =
        [
            "sessionSetup.earcon.validationNotOk",
            "sessionSetup.earcon.modePrivacyChange",
            "sessionSetup.earcon.confirmationRequired",
        ];


        Assert.Equal(expectedActive.ToHashSet(StringComparer.Ordinal), VoiceInterfaceResourceIds.ActiveVoiceShellResourceIds.ToHashSet(StringComparer.Ordinal));
        Assert.Equal(expectedCatalogOnly.ToHashSet(StringComparer.Ordinal), VoiceInterfaceResourceIds.CatalogOnlyStructureResourceIds.ToHashSet(StringComparer.Ordinal));
        Assert.Equal(expectedProducerless.ToHashSet(StringComparer.Ordinal), VoiceInterfaceResourceIds.ProducerlessEarconResourceIds.ToHashSet(StringComparer.Ordinal));


        var active = VoiceInterfaceResourceIds.ActiveVoiceShellResourceIds;
        var catalogOnly = VoiceInterfaceResourceIds.CatalogOnlyStructureResourceIds;
        var producerless = VoiceInterfaceResourceIds.ProducerlessEarconResourceIds;
        Assert.Empty(active.Intersect(catalogOnly, StringComparer.Ordinal));
        Assert.Empty(active.Intersect(producerless, StringComparer.Ordinal));
        Assert.Empty(catalogOnly.Intersect(producerless, StringComparer.Ordinal));


        var catalogIds = LoadResourceIds();
        foreach (var resourceId in active.Concat(catalogOnly).Concat(producerless))
        {
            Assert.Contains(resourceId, catalogIds);
        }
    }

    [Fact]
    public void EmbeddedVoiceResourceCatalog_MatchesDeclaredAndGeneratedResourceIds_Bidirectional()
    {
        // Zu den deklarierten Konstanten kommen die erzeugten Kennungen für die Sprachnamen.

        var declaredIds = typeof(VoiceInterfaceResourceIds)
            .GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .Select(field => (string)field.GetValue(null)!)
            .ToHashSet(StringComparer.Ordinal);
        Assert.Equal(138, declaredIds.Count);

        var resolver = new VoiceLanguageNameResourceIdResolver();
        var expected = new HashSet<string>(declaredIds, StringComparer.Ordinal);
        foreach (var language in VoiceInterfaceModelCatalog.SupportedLanguages)
        {
            Assert.True(expected.Add(resolver.Resolve(language)), $"Duplicate generated language-name ID for '{language}'.");
        }


        var catalogIds = LoadResourceIds();
        var missingInCatalog = expected.Except(catalogIds, StringComparer.Ordinal).OrderBy(id => id).ToArray();
        var unexpectedInCatalog = catalogIds.Except(expected, StringComparer.Ordinal).OrderBy(id => id).ToArray();
        Assert.True(
            missingInCatalog.Length == 0 && unexpectedInCatalog.Length == 0,
            "Catalog/declaration drift."
            + $" Missing in catalog: [{string.Join(", ", missingInCatalog)}]."
            + $" Unexpected in catalog: [{string.Join(", ", unexpectedInCatalog)}].");
    }

    private static IReadOnlyList<string> CanonicalVoiceShellResourceIds() =>
        VoiceInterfaceResourceIds.ActiveVoiceShellResourceIds
            .Concat(VoiceInterfaceResourceIds.CatalogOnlyStructureResourceIds)
            .Concat(VoiceInterfaceResourceIds.ProducerlessEarconResourceIds)
            .ToArray();
}
