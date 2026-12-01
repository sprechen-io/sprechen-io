using Sprechen.Contracts.Services;
using Sprechen.Contracts.Services.Loading;
using Sprechen.Mda.Contracts.V1.RuntimeArtifacts;

namespace Sprechen.Contracts.Tests;

internal static class EmbeddedContractsArtifacts
{
    public const string SampleSimpleDistributionPath = "apps/sample-simple/application-distribution.reference.json";

    public static MdaContractsStore CreateStore() => new(LoadBundle());

    public static MdaContractsBundle LoadBundle()
    {
        var (schemas, references) = LoadReferences();
        return new MdaContractsBundleConsistencyValidator().Validate(schemas, references);
    }

    public static (MdaSchemaBundle Schemas, MdaReferenceArtifacts References) LoadReferences()
    {
        var reader = new MdaArtifactReader();
        var schemas = new MdaSchemaBundleFactory(reader).Create();
        var references = new MdaReferenceArtifactLoader(reader).Load(schemas);
        return (schemas, references);
    }

    public static MdaArtifactReader WithSampleSimpleDistribution(Func<byte[]> readDistribution) =>
        new(
            path => path == SampleSimpleDistributionPath
                ? readDistribution()
                : MdaEmbeddedRuntimeArtifacts.ReadAllBytes(path),
            MdaEmbeddedRuntimeArtifacts.EnumerateJsonFileNames);
}
