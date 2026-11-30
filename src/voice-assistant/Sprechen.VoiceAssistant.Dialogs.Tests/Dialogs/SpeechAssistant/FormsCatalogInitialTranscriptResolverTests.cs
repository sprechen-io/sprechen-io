using Moq;
using Sprechen.Mda.Contracts.V1.Catalog;

namespace Sprechen.VoiceAssistant.Dialogs.Tests.Dialogs.SpeechAssistant;

public sealed class FormsCatalogInitialTranscriptResolverTests
{
    [Fact]
    public void Resolve_WithRecognizedCatalogIntent_ReturnsTrimmedTranscript()
    {
        var catalog = FormsCatalogIntentTestCatalog.Create();
        var resolver = CreateResolver();

        var result = resolver.Resolve(
            " eins ",
            catalog,
            [new ApplicationInfo("sample.catalog", "Katalog", "Katalog", [], DefaultFormId: "sample-form")],
            "de",
            PolitenessLevel.Formal);

        Assert.Equal("eins", result);
    }

    [Theory]
    [InlineData("de", "Katalog")]
    [InlineData("en", "Catalog")]
    [InlineData("fr", "Catalogue")]
    [InlineData("es", "Catálogo")]
    [InlineData("it", "Catalogo")]
    public void Resolve_WithLocalizedVisibleApplicationName_ReturnsTrimmedTranscript(
        string isoCode,
        string applicationName)
    {
        var catalog = FormsCatalogIntentTestCatalog.Create();
        var resolver = CreateResolver();

        var result = resolver.Resolve(
            $" {applicationName} ",
            catalog,
            [new ApplicationInfo("sample.catalog", applicationName, applicationName, [], DefaultFormId: "sample-form")],
            isoCode,
            PolitenessLevel.Formal);

        Assert.Equal(applicationName, result);
    }

    [Theory]
    [MemberData(nameof(FormsCatalogInitialTranscriptCases.InitialPhaseIntentCases), MemberType = typeof(FormsCatalogInitialTranscriptCases))]
    public void Resolve_WithEveryDefinedIntent_FollowsExplicitInitialPhasePolicy(
        FormsCatalogIntent intent,
        bool expectedActionable)
    {
        var catalog = FormsCatalogIntentTestCatalog.Create();
        var resolver = CreateResolver(CreateIntentResult(intent));

        var result = resolver.Resolve(
            " phase input ",
            catalog,
            [new ApplicationInfo("sample.catalog", "Katalog", "Katalog", [], DefaultFormId: "sample-form")],
            "de",
            PolitenessLevel.Formal);

        if (expectedActionable)
        {
            Assert.Equal("phase input", result);
        }
        else
        {
            Assert.Null(result);
        }
    }

    [Fact]
    public void InitialPhaseIntentCases_CoverEveryDefinedIntentExactlyOnce()
    {
        var expected = Enum.GetValues<FormsCatalogIntent>().OrderBy(static intent => intent).ToArray();

        var actual = FormsCatalogInitialTranscriptCases.InitialPhaseIntentCases()
            .Select(static values => (FormsCatalogIntent)values[0])
            .OrderBy(static intent => intent)
            .ToArray();

        Assert.Equal(expected, actual);
        Assert.Equal(actual.Length, actual.Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(FormsCatalogInitialTranscriptCases.PhaseInvalidLocalizedTranscripts), MemberType = typeof(FormsCatalogInitialTranscriptCases))]
    public void Resolve_WithPhaseInvalidLocalizedIntent_ReturnsNull(string isoCode, string transcript)
    {
        var catalog = FormsCatalogIntentTestCatalog.Create();
        var resolver = CreateResolver();

        var result = resolver.Resolve(
            transcript,
            catalog,
            [new ApplicationInfo("sample.catalog", "Katalog", "Katalog", [], DefaultFormId: "sample-form")],
            isoCode,
            PolitenessLevel.Formal);

        Assert.Null(result);
    }

    [Theory]
    [MemberData(nameof(FormsCatalogInitialTranscriptCases.EntryExecutableLocalizedTranscripts), MemberType = typeof(FormsCatalogInitialTranscriptCases))]
    public void Resolve_WithEntryExecutableLocalizedIntent_ReturnsTranscript(string isoCode, string transcript)
    {
        var catalog = FormsCatalogIntentTestCatalog.Create();
        var resolver = CreateResolver();

        var result = resolver.Resolve(
            transcript,
            catalog,
            [new ApplicationInfo("sample.catalog", "Katalog", "Katalog", [], DefaultFormId: "sample-form")],
            isoCode,
            PolitenessLevel.Formal);

        Assert.Equal(transcript, result);
    }

    [Fact]
    public void Resolve_WithAmbiguousApplicationCandidate_ReturnsTranscriptForSelectionRuntime()
    {
        var catalog = FormsCatalogIntentTestCatalog.Create();
        var resolver = CreateResolver();

        var result = resolver.Resolve(
            "Alpha",
            catalog,
            [
                new ApplicationInfo("alpha.catalog", "Alpha Catalog", "Alpha Catalog", [], DefaultFormId: "catalog-form"),
                new ApplicationInfo("alpha.forms", "Alpha Forms", "Alpha Forms", [], DefaultFormId: "forms-form")
            ],
            "de",
            PolitenessLevel.Formal);

        Assert.Equal("Alpha", result);
    }

    [Fact]
    public void Resolve_WithSelectByNameIntentAndVisibleCandidate_ReturnsTranscript()
    {
        var catalog = FormsCatalogIntentTestCatalog.Create();
        var resolver = CreateResolver(new FormsCatalogIntentResult(FormsCatalogIntent.SelectByName, TargetName: "Katalog"));

        var result = resolver.Resolve(
            " Katalog ",
            catalog,
            [new ApplicationInfo("sample.catalog", "Katalog", "Katalog", [], DefaultFormId: "sample-form")],
            "de",
            PolitenessLevel.Formal);

        Assert.Equal("Katalog", result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("...")]
    [InlineData("bitte Anwendungskatalog oeffnen")]
    public void Resolve_WithBlankOrNonActionableTranscript_ReturnsNull(string? transcript)
    {
        var catalog = FormsCatalogIntentTestCatalog.Create();
        var resolver = CreateResolver();

        var result = resolver.Resolve(
            transcript,
            catalog,
            [
                new ApplicationInfo("alpha", "Alpha", "Alpha", [], DefaultFormId: "alpha-form"),
                new ApplicationInfo("beta", "Beta", "Beta", [], DefaultFormId: "beta-form")
            ],
            "de",
            PolitenessLevel.Formal);

        Assert.Null(result);
    }

    private static FormsCatalogInitialTranscriptResolver CreateResolver()
        => new(CatalogIntentParserFixtures.CreateParser(), new ApplicationMatcher());

    private static FormsCatalogIntentResult CreateIntentResult(FormsCatalogIntent intent)
        => intent switch
        {
            FormsCatalogIntent.Unknown => new FormsCatalogIntentResult(intent, TargetName: "missing"),
            FormsCatalogIntent.Search => new FormsCatalogIntentResult(intent, Query: "katalog"),
            FormsCatalogIntent.SelectByName => new FormsCatalogIntentResult(intent, TargetName: "missing"),
            FormsCatalogIntent.OpenCandidate => new FormsCatalogIntentResult(intent, TargetName: "missing"),
            FormsCatalogIntent.SelectByNumber => new FormsCatalogIntentResult(intent, Number: 1),
            FormsCatalogIntent.Describe => new FormsCatalogIntentResult(intent, TargetName: "Katalog"),
            FormsCatalogIntent.ChangeLanguage => new FormsCatalogIntentResult(intent, LanguageArgument: "de"),
            _ => new FormsCatalogIntentResult(intent)
        };

    private static FormsCatalogInitialTranscriptResolver CreateResolver(FormsCatalogIntentResult intentResult)
    {
        var parser = new Mock<IFormsCatalogIntentParser>(MockBehavior.Strict);
        parser
            .Setup(candidate => candidate.Parse(
                It.IsAny<FormsCatalog>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<PolitenessLevel>()))
            .Returns(intentResult);

        return new FormsCatalogInitialTranscriptResolver(parser.Object, new ApplicationMatcher());
    }
}
