using System.Text;
using Sprechen.Contracts.Services.Loading;
using Xunit;
using static Sprechen.Contracts.Tests.EmbeddedContractsArtifacts;
using static Sprechen.Contracts.Tests.Services.Loading.FormsCatalogTestJson;

namespace Sprechen.Contracts.Tests.Services.Loading;

/// <summary>
/// Prüft, dass der Katalog alle Anwendungen der Distributionen enthält und ungültige Distributionen den Ladevorgang abbrechen.
/// </summary>
public sealed class FormsCatalogReferenceArtifactLoaderTests
{
    [Fact]
    public void Load_WhenEveryDistributionStandsAgainstItsDocument_ServesEveryDeclaredApplication()
    {
        var loaded = EmbeddedFormsCatalog.Load();

        Assert.Equal(["sample.complex", "sample.simple", "study.umfrage"], ApplicationIds(loaded.Artifact.Content));
    }

    [Fact]
    public void Load_WhenADistributionDeclaresNoApplication_FailsInsteadOfDroppingIt()
    {
        var schemas = new MdaSchemaBundleFactory(new MdaArtifactReader()).Create();
        var reader = WithSampleSimpleDistribution(
            () => Encoding.UTF8.GetBytes("""{"distributionId":"sample.simple","applications":[]}"""));

        var ex = Assert.Throws<InvalidOperationException>(
            () => new FormsCatalogReferenceArtifactLoader(reader, new MdaReferenceJsonModelReader())
                .Load(schemas.FormsCatalogSchema, schemas.ApplicationDistributionSchema));

        Assert.Contains($"Schema validation failed ({SampleSimpleDistributionPath})", ex.Message, StringComparison.Ordinal);
    }
}
