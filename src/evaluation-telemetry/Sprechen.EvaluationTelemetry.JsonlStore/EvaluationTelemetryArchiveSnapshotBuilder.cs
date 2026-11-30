using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Sprechen.EvaluationTelemetry.Ingestion;

namespace Sprechen.EvaluationTelemetry.JsonlStore;

/// <summary>
/// Erzeugt ein geprüftes ZIP-Archiv auf einem temporären Dateistream
/// und übergibt dessen Freigabe an den Empfänger.
/// </summary>
internal sealed class EvaluationTelemetryArchiveSnapshotBuilder
{
    private readonly EvaluationTelemetryArchivePartitionWriter _partitionWriter;

    public EvaluationTelemetryArchiveSnapshotBuilder(
        IEvaluationTelemetryLedgerRecordValidator ledgerRecordValidator)
    {
        _partitionWriter = new EvaluationTelemetryArchivePartitionWriter(ledgerRecordValidator);
    }

    internal async Task<EvaluationTelemetryArchiveSnapshot> BuildAsync(
        string dataDirectory,
        CancellationToken cancellationToken)
    {
        var generatedAtUtc = DateTimeOffset.UtcNow;
        var partitions = new List<EvaluationTelemetryArchivePartition>();
        var observedEventIds = new HashSet<string>(StringComparer.Ordinal);
        var ledgerPaths = Directory
            .EnumerateFiles(dataDirectory, "*.jsonl", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var archivePath = Path.Combine(
            dataDirectory,
            $".evaluation-telemetry-archive-{Guid.NewGuid():N}.tmp");
        FileStream? archiveStream = null;
        try
        {
            archiveStream = new FileStream(
                archivePath,
                FileMode.CreateNew,
                FileAccess.ReadWrite,
                FileShare.Read,
                bufferSize: 81920,
                FileOptions.Asynchronous | FileOptions.SequentialScan | FileOptions.DeleteOnClose);
            if (OperatingSystem.IsLinux())
            {
                // Unter Linux bleibt der geöffnete Stream nach Entfernen des Verzeichniseintrags lesbar.
                // So bleibt auch bei einem Prozessabbruch kein benanntes temporäres Archiv zurück.
                File.Delete(archivePath);
            }

            using (var archive = new ZipArchive(archiveStream, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var ledgerPath in ledgerPaths)
                {
                    var relativePath = Path.GetRelativePath(dataDirectory, ledgerPath)
                        .Replace(Path.DirectorySeparatorChar, '/');
                    var archivePathForLedger = $"partitions/{relativePath}";
                    var entry = archive.CreateEntry(archivePathForLedger, CompressionLevel.Optimal);
                    entry.LastWriteTime = generatedAtUtc;
                    await using var entryStream = entry.Open();
                    var partition = await _partitionWriter.CopyAsync(
                            ledgerPath,
                            archivePathForLedger,
                            entryStream,
                            observedEventIds,
                            cancellationToken)
                        .ConfigureAwait(false);
                    partitions.Add(partition);
                }

                var manifest = new EvaluationTelemetryArchiveManifest(
                    SchemaVersion: 1,
                    GeneratedAtUtc: generatedAtUtc.UtcDateTime,
                    PartitionCount: partitions.Count,
                    EventCount: partitions.Sum(static partition => partition.EventCount),
                    Partitions: partitions);
                var manifestEntry = archive.CreateEntry("archive-manifest.json", CompressionLevel.Optimal);
                manifestEntry.LastWriteTime = generatedAtUtc;
                await using var manifestStream = manifestEntry.Open();
                await JsonSerializer.SerializeAsync(
                    manifestStream,
                    manifest,
                    EvaluationTelemetryArchiveManifest.SerializerOptions,
                    cancellationToken).ConfigureAwait(false);
            }

            await archiveStream.FlushAsync(cancellationToken).ConfigureAwait(false);
            archiveStream.Position = 0;
            var sha256 = Convert.ToHexStringLower(
                await SHA256.HashDataAsync(archiveStream, cancellationToken).ConfigureAwait(false));
            archiveStream.Position = 0;
            var snapshot = new EvaluationTelemetryArchiveSnapshot(
                archiveStream,
                sha256,
                partitions.Count,
                partitions.Sum(static partition => partition.EventCount),
                generatedAtUtc);
            archiveStream = null;
            return snapshot;
        }
        finally
        {
            if (archiveStream is not null)
            {
                await archiveStream.DisposeAsync().ConfigureAwait(false);
                if (File.Exists(archivePath))
                {
                    File.Delete(archivePath);
                }
            }
        }
    }
}
