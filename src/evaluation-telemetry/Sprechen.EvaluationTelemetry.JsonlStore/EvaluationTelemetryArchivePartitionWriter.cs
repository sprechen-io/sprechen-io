using System.Security.Cryptography;
using System.Text;
using Sprechen.EvaluationTelemetry.Ingestion;

namespace Sprechen.EvaluationTelemetry.JsonlStore;

/// <summary>
/// Kopiert kanonische JSONL-Datensätze und ermittelt die Prüfsumme der Partition.
/// </summary>
internal sealed class EvaluationTelemetryArchivePartitionWriter(
    IEvaluationTelemetryLedgerRecordValidator ledgerRecordValidator)
{
    private static readonly UTF8Encoding Utf8NoBomStrict = new(
        encoderShouldEmitUTF8Identifier: false,
        throwOnInvalidBytes: true);
    private static readonly byte[] LineFeedBytes = [(byte)'\n'];

    internal async Task<EvaluationTelemetryArchivePartition> CopyAsync(
        string ledgerPath,
        string archivePath,
        Stream destination,
        HashSet<string> observedEventIds,
        CancellationToken cancellationToken)
    {
        await using var source = new FileStream(
            ledgerPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 8192,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        if (source.Length == 0)
        {
            throw new InvalidDataException($"The JSONL ledger '{ledgerPath}' is empty.");
        }

        var readBuffer = new byte[8192];
        var lineBuffer = new byte[EvaluationTelemetryIngestionLimits.MaximumEnvelopeBytes];
        var lineLength = 0;
        var eventCount = 0;
        long byteLength = 0;
        using var partitionHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

        while (await source.ReadAsync(readBuffer, cancellationToken).ConfigureAwait(false) is var bytesRead
            && bytesRead > 0)
        {
            for (var index = 0; index < bytesRead; index++)
            {
                var value = readBuffer[index];
                if (value == (byte)'\r')
                {
                    throw new InvalidDataException($"The JSONL ledger '{ledgerPath}' contains a CR byte.");
                }

                if (value != (byte)'\n')
                {
                    if (lineLength == lineBuffer.Length)
                    {
                        throw new InvalidDataException(
                            $"The JSONL ledger '{ledgerPath}' contains an envelope beyond the bounded ingestion size.");
                    }

                    lineBuffer[lineLength++] = value;
                    continue;
                }

                if (lineLength == 0)
                {
                    throw new InvalidDataException($"The JSONL ledger '{ledgerPath}' contains an empty line.");
                }

                ValidateLine(ledgerPath, lineBuffer, lineLength, eventCount + 1, observedEventIds);

                await destination.WriteAsync(lineBuffer.AsMemory(0, lineLength), cancellationToken)
                    .ConfigureAwait(false);
                await destination.WriteAsync(LineFeedBytes, cancellationToken).ConfigureAwait(false);
                partitionHash.AppendData(lineBuffer, 0, lineLength);
                partitionHash.AppendData(LineFeedBytes);
                byteLength += lineLength + 1;
                eventCount++;
                lineLength = 0;
            }
        }

        if (lineLength != 0)
        {
            throw new InvalidDataException($"The JSONL ledger '{ledgerPath}' is not newline-terminated.");
        }

        if (eventCount == 0)
        {
            throw new InvalidDataException($"The JSONL ledger '{ledgerPath}' is empty.");
        }

        return new EvaluationTelemetryArchivePartition(
            archivePath,
            Convert.ToHexStringLower(partitionHash.GetHashAndReset()),
            byteLength,
            eventCount);
    }

    private void ValidateLine(
        string ledgerPath,
        byte[] lineBuffer,
        int lineLength,
        int lineNumber,
        HashSet<string> observedEventIds)
    {
        string line;
        try
        {
            line = Utf8NoBomStrict.GetString(lineBuffer, 0, lineLength);
        }
        catch (DecoderFallbackException ex)
        {
            throw new InvalidDataException($"The JSONL ledger '{ledgerPath}' is not valid UTF-8.", ex);
        }

        var reading = ledgerRecordValidator.ReadCanonicalLine(line);
        if (reading.Record is not { } record)
        {
            throw new InvalidDataException(
                $"The JSONL ledger '{ledgerPath}' refuses line {lineNumber}: {reading.Refusal}");
        }

        if (!observedEventIds.Add(record.EventId))
        {
            throw new InvalidDataException(
                $"The evaluation telemetry ledgers contain duplicate event identifier '{record.EventId}'.");
        }
    }
}
