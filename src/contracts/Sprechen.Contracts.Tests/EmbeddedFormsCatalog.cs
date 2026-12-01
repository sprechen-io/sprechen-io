using Sprechen.Contracts.Services.Loading;

namespace Sprechen.Contracts.Tests;

/// <summary>
/// Erzeugt Testkataloge mit dem regulären Ladeverfahren, damit die Tests
/// dieselben Artefakte wie der Vertragsdienst verwenden.
/// </summary>
internal static class EmbeddedFormsCatalog
{
    public const string SelectionDialogPath =
        "navigationsmodell/reference-contracts/application-selection-dialogs/application-selection-dialog.default.reference.json";
    public const string SelectionDialogProfilePath =
        "navigationsmodell/reference-contracts/application-selection-dialog-profiles/application-selection-dialog-profile.default.reference.json";

    private static readonly Lazy<byte[]> Composed = new(() => Load().Artifact.Content);

    public static byte[] ComposedBytes()
    {
        return Composed.Value;
    }

    public static FormsCatalogReferenceArtifact Load()
    {
        var artifactReader = new MdaArtifactReader();
        var schemas = new MdaSchemaBundleFactory(artifactReader).Create();

        return new FormsCatalogReferenceArtifactLoader(artifactReader, new MdaReferenceJsonModelReader())
            .Load(schemas.FormsCatalogSchema, schemas.ApplicationDistributionSchema);
    }
}
